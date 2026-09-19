using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Playground.Progress;

// ── Mark a step as visited ────────────────────────────────────────────────────

/// <summary>Records that the signed-in user opened a step of a lesson.</summary>
public sealed record MarkStepVisitedCommand(
    Guid LessonId,
    LessonStep Step,
    bool IncludeUnpublished = false) : ICommand;

internal sealed class MarkStepVisitedCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<LessonProgress> progressRepo)
    : ICommandHandler<MarkStepVisitedCommand>
{
    public async Task<Result> Handle(MarkStepVisitedCommand request, CancellationToken cancellationToken)
    {
        var exists = await lessonRepo.AnyAsync(
            l => l.Id == request.LessonId && (request.IncludeUnpublished || l.IsPublished), cancellationToken);
        if (!exists)
            return PlaygroundErrors.LessonNotFound;

        var progress = await LessonProgressState.GetOrCreateAsync(
            progressRepo, currentUser.UserId, request.LessonId, cancellationToken);

        var visited = LessonProgressState.Visited(progress);
        if (visited.Add(request.Step.ToString()))
        {
            LessonProgressState.SetVisited(progress, visited);
            LessonProgressState.MarkChanged(progressRepo, progress);
        }

        return Result.Success();
    }
}

// ── Reset quiz ────────────────────────────────────────────────────────────────

/// <summary>Clears the signed-in user's quiz answers for a lesson so they can retake it.</summary>
public sealed record ResetQuizCommand(Guid LessonId) : ICommand;

internal sealed class ResetQuizCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<LessonProgress> progressRepo)
    : ICommandHandler<ResetQuizCommand>
{
    public async Task<Result> Handle(ResetQuizCommand request, CancellationToken cancellationToken)
    {
        var userId   = currentUser.UserId;
        var progress = await progressRepo.GetAll()
            .FirstOrDefaultAsync(p => p.UserId == userId && p.LessonId == request.LessonId, cancellationToken);

        if (progress is null)
            return Result.Success();

        LessonProgressState.SetAnswers(progress, []);
        progressRepo.Update(progress);
        return Result.Success();
    }
}
