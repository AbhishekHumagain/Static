using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Moderation.Commands;

/// <summary>
/// Takes a piece of content out of students' view without deleting it. The author keeps
/// it and can publish it again.
/// </summary>
/// <param name="Reason">Optional note passed on to the author.</param>
public sealed record UnpublishContentCommand(ModerationFeature Feature, Guid Id, string? Reason) : ICommand;

/// <summary>
/// Makes a piece of content visible to students, typically to reverse an unpublish.
/// Only content written by a teacher or an administrator can be published.
/// </summary>
/// <param name="Reason">Optional note passed on to the author.</param>
public sealed record PublishContentCommand(ModerationFeature Feature, Guid Id, string? Reason) : ICommand;

/// <summary>Deletes a piece of content, whoever owns it.</summary>
/// <param name="Reason">Optional note passed on to the author.</param>
public sealed record DeleteContentCommand(ModerationFeature Feature, Guid Id, string? Reason) : ICommand;

internal sealed class UnpublishContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<UnpublishContentCommand>
{
    public Task<Result> Handle(UnpublishContentCommand request, CancellationToken cancellationToken) =>
        moderator.ApplyAsync(request.Feature, request.Id, request.Reason, ModerationAction.Unpublish, cancellationToken);
}

internal sealed class PublishContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<PublishContentCommand>
{
    public Task<Result> Handle(PublishContentCommand request, CancellationToken cancellationToken) =>
        moderator.ApplyAsync(request.Feature, request.Id, request.Reason, ModerationAction.Publish, cancellationToken);
}

internal sealed class DeleteContentCommandHandler(ContentModerator moderator)
    : ICommandHandler<DeleteContentCommand>
{
    public Task<Result> Handle(DeleteContentCommand request, CancellationToken cancellationToken) =>
        moderator.ApplyAsync(request.Feature, request.Id, request.Reason, ModerationAction.Delete, cancellationToken);
}

internal enum ModerationAction { Unpublish, Publish, Delete }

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
    IGenericRepository<User> userRepo,
    INotificationPublisher notifications)
{
    public async Task<Result> ApplyAsync(
        ModerationFeature feature, Guid id, string? reason, ModerationAction action, CancellationToken ct)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason?.Length > ModerationErrors.MaxReasonLength)
            return ModerationErrors.ReasonTooLong;

        var outcome = feature switch
        {
            // A lesson is staff content by definition; it has no author flag to set.
            ModerationFeature.Playground => await ModerateAsync(
                lessonRepo, id, action, requiresStaffAuthor: false,
                l => l.Title, l => l.CreatorUserId, l => l.IsPublished,
                (l, published) => l.IsPublished = published, ct),

            // Students only ever see a document that is both published and marked as staff
            // content, so publishing sets both.
            ModerationFeature.Uml => await ModerateAsync(
                umlRepo, id, action, requiresStaffAuthor: true,
                d => d.Title, d => d.OwnerId, d => d.IsPublished,
                (d, published) => { d.IsPublished = published; if (published) d.IsTeacherContent = true; }, ct),

            ModerationFeature.Srs => await ModerateAsync(
                srsRepo, id, action, requiresStaffAuthor: true,
                d => d.Title, d => d.OwnerId, d => d.IsPublished,
                (d, published) => { d.IsPublished = published; if (published) d.IsTeacherContent = true; }, ct),

            ModerationFeature.Wbs => await ModerateAsync(
                wbsRepo, id, action, requiresStaffAuthor: true,
                d => d.Title, d => d.OwnerId, d => d.IsPublished,
                (d, published) => { d.IsPublished = published; if (published) d.IsTeacherContent = true; }, ct),

            _ => Outcome.Missing
        };

        if (outcome.Error is { } error)
            return error;

        // An action that changed nothing (unpublishing what is already unpublished) is not
        // worth telling anyone about.
        if (!outcome.Changed)
            return Result.Success();

        // Administrators are not notified about their own content.
        if (outcome.OwnerId is { } ownerId && ownerId != currentUser.UserId)
            await notifications.PublishAsync(AuthorNotice(feature, id, outcome.Title, ownerId, reason, action), ct);

        // Newly visible content is announced to students exactly as if its author had
        // published it.
        if (action == ModerationAction.Publish)
            await notifications.PublishToStudentsAsync(
                userRepo,
                feature == ModerationFeature.Playground ? NotificationType.LessonPublished : NotificationType.DocumentPublished,
                $"New {feature.Noun()}: {outcome.Title}",
                feature == ModerationFeature.Playground
                    ? "A new lesson is ready for you."
                    : $"Your teacher shared a {feature.Noun()} with you.",
                feature.Link(id),
                ct);

        return Result.Success();
    }

    private sealed record Outcome(string Title, Guid? OwnerId, bool Changed, Error? Error = null)
    {
        public static readonly Outcome Missing = new(string.Empty, null, false, ModerationErrors.ContentNotFound);
    }

    private async Task<Outcome> ModerateAsync<T>(
        IGenericRepository<T> repo,
        Guid id,
        ModerationAction action,
        bool requiresStaffAuthor,
        Func<T, string> title,
        Func<T, Guid?> ownerId,
        Func<T, bool> isPublished,
        Action<T, bool> setPublished,
        CancellationToken ct)
        where T : Domain.Common.BaseAuditableEntity
    {
        var entity = await repo.GetAll().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null) return Outcome.Missing;

        var owner = ownerId(entity);

        switch (action)
        {
            case ModerationAction.Delete:
                await repo.DeleteAsync(id, ct);
                return new Outcome(title(entity), owner, Changed: true);

            case ModerationAction.Publish when isPublished(entity):
            case ModerationAction.Unpublish when !isPublished(entity):
                return new Outcome(title(entity), owner, Changed: false);

            case ModerationAction.Publish:
                if (requiresStaffAuthor && !await IsStaffAsync(owner, ct))
                    return new Outcome(title(entity), owner, false, ModerationErrors.StudentContent);
                break;
        }

        setPublished(entity, action == ModerationAction.Publish);
        repo.Update(entity);
        return new Outcome(title(entity), owner, Changed: true);
    }

    /// <summary>Whether the author is a teacher or an administrator, going by their user record.</summary>
    private async Task<bool> IsStaffAsync(Guid? ownerId, CancellationToken ct) =>
        ownerId is { } id && await userRepo.GetAllNoTracking().AnyAsync(
            u => u.Id == id && (u.Role == StaticRole.Teacher || u.Role == StaticRole.SuperAdmin), ct);

    private static NotificationMessage AuthorNotice(
        ModerationFeature feature, Guid id, string title, Guid ownerId, string? reason, ModerationAction action)
    {
        var noun = feature.Noun();

        var (heading, message) = action switch
        {
            ModerationAction.Delete =>
                ($"Your {noun} was removed", $"\"{title}\" was removed by an administrator."),
            ModerationAction.Publish =>
                ($"Your {noun} was published", $"\"{title}\" was published by an administrator and is visible to students."),
            _ =>
                ($"Your {noun} was unpublished",
                 $"\"{title}\" is no longer visible to students. You still have it and can publish it again.")
        };

        if (reason is not null)
            message += $" Reason: {reason}";

        return NotificationMessage.For(
            ownerId,
            NotificationType.ContentModerated,
            heading,
            message,
            // A deleted document has nowhere to link to.
            link: action == ModerationAction.Delete ? null : feature.Link(id));
    }
}
