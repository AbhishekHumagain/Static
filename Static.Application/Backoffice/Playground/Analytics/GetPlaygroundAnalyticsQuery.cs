using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground.Progress;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Analytics;

/// <summary>
/// Student progress across every lesson, for teachers. Counts are derived from the saved
/// progress rows with the same rules a student's own progress uses, so the two always agree.
/// </summary>
public sealed record GetPlaygroundAnalyticsQuery : IQuery<PlaygroundAnalyticsDto>;

internal sealed class GetPlaygroundAnalyticsQueryHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<LessonProgress> progressRepo,
    IGenericRepository<QuizQuestion> questionRepo,
    IGenericRepository<User> userRepo)
    : IQueryHandler<GetPlaygroundAnalyticsQuery, PlaygroundAnalyticsDto>
{
    public async Task<Result<PlaygroundAnalyticsDto>> Handle(
        GetPlaygroundAnalyticsQuery request, CancellationToken cancellationToken)
    {
        // Teachers and admins open lessons to preview them, which saves progress too.
        // Leave theirs out so the figures describe students only.
        var staffIds = await userRepo.GetAllNoTracking()
            .Where(u => u.Role != StaticRole.Student)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var lessons = await lessonRepo.GetAllNoTracking()
            .OrderBy(l => l.Category)
            .ThenBy(l => l.OrderIndex)
            .Select(l => new { l.Id, l.Title, l.Category, l.IsPublished })
            .ToListAsync(cancellationToken);

        var correctOptionByQuestion = (await questionRepo.GetAllNoTracking()
                .Select(q => new { q.Id, q.LessonId, q.CorrectOptionIndex })
                .ToListAsync(cancellationToken))
            .ToLookup(q => q.LessonId);

        var rowsByLesson = (await progressRepo.GetAllNoTracking()
                .Where(p => !staffIds.Contains(p.UserId))
                .ToListAsync(cancellationToken))
            .ToLookup(p => p.LessonId);

        var learners = new HashSet<Guid>();

        var perLesson = lessons.Select(lesson =>
        {
            var questions = correctOptionByQuestion[lesson.Id].ToList();
            int completed = 0, answered = 0, correct = 0;

            foreach (var row in rowsByLesson[lesson.Id])
            {
                learners.Add(row.UserId);

                var visited = LessonProgressState.Visited(row);
                var answers = LessonProgressState.Answers(row);

                // Only answers to questions that still exist count.
                var graded = questions.Where(q => answers.ContainsKey(q.Id)).ToList();
                answered += graded.Count;
                correct  += graded.Count(q => answers[q.Id] == q.CorrectOptionIndex);

                var quizDone = LessonProgressState.IsQuizDone(visited, questions.Count, graded.Count);
                if (LessonProgressState.IsComplete(visited, quizDone)) completed++;
            }

            return new LessonAnalyticsDto(
                lesson.Id,
                lesson.Title,
                lesson.Category,
                lesson.IsPublished,
                rowsByLesson[lesson.Id].Count(),
                completed,
                answered,
                correct);
        }).ToList();

        return Result<PlaygroundAnalyticsDto>.From(new PlaygroundAnalyticsDto(
            learners.Count,
            perLesson.Sum(l => l.Started),
            perLesson.Sum(l => l.Completed),
            perLesson.Sum(l => l.QuizAnswers),
            perLesson.Sum(l => l.QuizCorrect),
            perLesson));
    }
}
