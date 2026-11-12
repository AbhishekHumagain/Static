using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Playground.Progress;

/// <summary>The signed-in user's progress for every lesson they've started, optionally in one category.</summary>
public sealed record GetMyProgressQuery(LessonCategory? Category = null) : IQuery<List<LessonProgressDto>>;

internal sealed class GetMyProgressQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<LessonProgress> progressRepo,
    IGenericRepository<QuizQuestion> questionRepo)
    : IQueryHandler<GetMyProgressQuery, List<LessonProgressDto>>
{
    public async Task<Result<List<LessonProgressDto>>> Handle(
        GetMyProgressQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var rows = await progressRepo.GetAllNoTracking()
            .Where(p => p.UserId == userId &&
                        (request.Category == null || p.Lesson.Category == request.Category))
            .ToListAsync(cancellationToken);

        var lessonIds = rows.Select(r => r.LessonId).ToList();
        var questions = await questionRepo.GetAllNoTracking()
            .Where(q => lessonIds.Contains(q.LessonId))
            .Select(q => new { q.Id, q.LessonId, q.CorrectOptionIndex, q.Explanation })
            .ToListAsync(cancellationToken);

        var result = rows.Select(row =>
        {
            var visited   = LessonProgressState.Visited(row);
            var answers   = LessonProgressState.Answers(row);
            var lessonQs  = questions.Where(q => q.LessonId == row.LessonId).ToList();

            // Only answers to questions that still exist count.
            var graded = lessonQs
                .Where(q => answers.ContainsKey(q.Id))
                .Select(q => new QuizAnswerStateDto(
                    q.Id, answers[q.Id], answers[q.Id] == q.CorrectOptionIndex, q.CorrectOptionIndex, q.Explanation))
                .ToList();

            var quizDone = LessonProgressState.IsQuizDone(visited, lessonQs.Count, graded.Count);

            return new LessonProgressDto(
                row.LessonId,
                visited.ToList(),
                graded,
                LessonProgressState.ChallengesPassed(row).ToList(),
                quizDone,
                LessonProgressState.IsComplete(visited, quizDone));
        }).ToList();

        return Result<List<LessonProgressDto>>.From(result);
    }
}
