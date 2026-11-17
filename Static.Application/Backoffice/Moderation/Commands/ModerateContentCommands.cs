using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Moderation.Commands;

/// <summary>
/// Takes a piece of content out of students' view without deleting it. The author keeps
/// it and can publish it again.
/// </summary>
/// <param name="Reason">Optional note passed on to the author.</param>
public sealed record UnpublishContentCommand(ModerationFeature Feature, Guid Id, string? Reason) : ICommand;

/// <summary>Deletes a piece of content, whoever owns it.</summary>
/// <param name="Reason">Optional note passed on to the author.</param>
public sealed record DeleteContentCommand(ModerationFeature Feature, Guid Id, string? Reason) : ICommand;

internal sealed class UnpublishContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<UnpublishContentCommand>
{
    public Task<Result> Handle(UnpublishContentCommand request, CancellationToken cancellationToken) =>
        moderator.ApplyAsync(request.Feature, request.Id, request.Reason, delete: false, cancellationToken);
}

internal sealed class DeleteContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<DeleteContentCommand>
{
    public Task<Result> Handle(DeleteContentCommand request, CancellationToken cancellationToken) =>
        moderator.ApplyAsync(request.Feature, request.Id, request.Reason, delete: true, cancellationToken);
}

/// <summary>
/// Carries out a moderation action on any feature's content and tells the author.
/// <para>
/// Unlike the owner-facing commands, nothing here checks who owns the content: the
/// caller is an administrator, which the controller enforces.
/// </para>
/// </summary>
internal sealed class ContentModerator(
    ICurrentUserService currentUser,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<SrsDocument> srsRepo,
    IGenericRepository<WbsDocument> wbsRepo,
    INotificationPublisher notifications)
{
    public async Task<Result> ApplyAsync(
        ModerationFeature feature, Guid id, string? reason, bool delete, CancellationToken ct)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason?.Length > ModerationErrors.MaxReasonLength)
            return ModerationErrors.ReasonTooLong;

        var target = feature switch
        {
            ModerationFeature.Playground => await ModerateAsync(
                lessonRepo, id, l => l.Title, l => l.CreatorUserId, l => l.IsPublished, l => l.IsPublished = false, delete, ct),
            ModerationFeature.Uml => await ModerateAsync(
                umlRepo, id, d => d.Title, d => d.OwnerId, d => d.IsPublished, d => d.IsPublished = false, delete, ct),
            ModerationFeature.Srs => await ModerateAsync(
                srsRepo, id, d => d.Title, d => d.OwnerId, d => d.IsPublished, d => d.IsPublished = false, delete, ct),
            ModerationFeature.Wbs => await ModerateAsync(
                wbsRepo, id, d => d.Title, d => d.OwnerId, d => d.IsPublished, d => d.IsPublished = false, delete, ct),
            _ => null
        };

        if (target is null)
            return ModerationErrors.ContentNotFound;

        // Unpublishing something that is already unpublished changes nothing, so there is
        // nothing to tell the author. Administrators are not notified about their own content.
        if (target.Changed && target.OwnerId is { } ownerId && ownerId != currentUser.UserId)
            await notifications.PublishAsync(Notice(feature, id, target.Title, ownerId, reason, delete), ct);

        return Result.Success();
    }

    private sealed record Target(string Title, Guid? OwnerId, bool Changed);

    private static async Task<Target?> ModerateAsync<T>(
        IGenericRepository<T> repo,
        Guid id,
        Func<T, string> title,
        Func<T, Guid?> ownerId,
        Func<T, bool> isPublished,
        Action<T> unpublish,
        bool delete,
        CancellationToken ct)
        where T : Domain.Common.BaseAuditableEntity
    {
        var entity = await repo.GetAll().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null) return null;

        if (delete)
        {
            await repo.DeleteAsync(id, ct);
            return new Target(title(entity), ownerId(entity), Changed: true);
        }

        if (!isPublished(entity))
            return new Target(title(entity), ownerId(entity), Changed: false);

        unpublish(entity);
        repo.Update(entity);
        return new Target(title(entity), ownerId(entity), Changed: true);
    }

    private static NotificationMessage Notice(
        ModerationFeature feature, Guid id, string title, Guid ownerId, string? reason, bool delete)
    {
        var noun = feature.Noun();

        var message = delete
            ? $"\"{title}\" was removed by an administrator."
            : $"\"{title}\" is no longer visible to students. You still have it and can publish it again.";

        if (reason is not null)
            message += $" Reason: {reason}";

        return NotificationMessage.For(
            ownerId,
            NotificationType.ContentModerated,
            delete ? $"Your {noun} was removed" : $"Your {noun} was unpublished",
            message,
            // A deleted document has nowhere to link to.
            link: delete ? null : feature.Link(id));
    }
}
