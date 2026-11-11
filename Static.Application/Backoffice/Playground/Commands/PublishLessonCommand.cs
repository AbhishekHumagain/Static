using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>
/// Publishes or un-publishes a lesson so students can (or can no longer) see it.
/// Only teachers and superadmins may call this (enforced at the controller level via role auth).
/// </summary>
public sealed record PublishLessonCommand(Guid Id, bool IsPublished) : ICommand;

internal sealed class PublishLessonCommandHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<User> userRepo,
    INotificationPublisher notifications)
    : ICommandHandler<PublishLessonCommand>
{
    public async Task<Result> Handle(
        PublishLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await lessonRepo.GetAll()
            .Where(l => l.Id == request.Id && !l.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (lesson is null)
            return PlaygroundErrors.LessonNotFound;

        var wasPublished = lesson.IsPublished;

        lesson.IsPublished = request.IsPublished;
        lessonRepo.Update(lesson);

        // Only on the transition into published. Re-publishing an already-public lesson
        // must not notify everyone a second time.
        if (!wasPublished && request.IsPublished)
            await NotifyStudentsAsync(lesson, cancellationToken);

        return Result.Success();
    }

    /// <summary>
    /// Fans the announcement out to every student, one message each so each recipient
    /// keeps independent read state.
    /// </summary>
    private async Task NotifyStudentsAsync(Lesson lesson, CancellationToken ct)
    {
        var studentIds = await userRepo.GetAllNoTracking()
            .Where(u => u.Role == StaticRole.Student)
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (studentIds.Count == 0) return;

        await notifications.PublishManyAsync(
            studentIds.Select(id => NotificationMessage.For(
                id,
                NotificationType.LessonPublished,
                $"New lesson: {lesson.Title}",
                $"A new {lesson.Category} lesson is ready for you.",
                link: "/playground")),
            ct);
    }
}
