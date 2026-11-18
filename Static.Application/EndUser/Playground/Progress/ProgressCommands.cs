using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;

namespace Static.Application.EndUser.Playground.Progress;

// ── Mark a step as visited ────────────────────────────────────────────────────

/// <summary>Records that the signed-in user opened a step of a lesson.</summary>
public sealed record MarkStepVisitedCommand(
    Guid LessonId,
    LessonStep Step) : ICommand;

internal sealed class MarkStepVisitedCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<LessonProgress> progressRepo,
    INotificationPublisher notifications)
    : ICommandHandler<MarkStepVisitedCommand>
{
    private static readonly int StepCount = Enum.GetValues<LessonStep>().Length;

    public async Task<Result> Handle(MarkStepVisitedCommand request, CancellationToken cancellationToken)
    {
        // Staff may use lessons that are still drafts; decided here, from who is asking,
        // rather than trusted from whoever sent the request.
        var includeDrafts = currentUser.IsStaff;

        var lesson = await lessonRepo.GetAllNoTracking()
            .Where(l => l.Id == request.LessonId && (includeDrafts || l.IsPublished))
            .Select(l => new { l.Id, l.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        var progress = await LessonProgressState.GetOrCreateAsync(
            progressRepo, currentUser.UserId, request.LessonId, cancellationToken);

        var visited       = LessonProgressState.Visited(progress);
        var wasComplete   = visited.Count >= StepCount;
        var newlyVisited  = visited.Add(request.Step.ToString());

        if (newlyVisited)
        {
            LessonProgressState.SetVisited(progress, visited);
            LessonProgressState.MarkChanged(progressRepo, progress);
        }

        // Fires once, on the step that completes the set. `wasComplete` guards against
        // re-notifying when an already-finished lesson is revisited.
        if (!wasComplete && visited.Count >= StepCount)
        {
            await notifications.PublishAsync(
                NotificationMessage.For(
                    currentUser.UserId,
                    NotificationType.LessonCompleted,
                    $"Lesson complete: {lesson.Title}",
                    "You've worked through every step. Nice going.",
                    link: "/playground"),
                cancellationToken);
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
