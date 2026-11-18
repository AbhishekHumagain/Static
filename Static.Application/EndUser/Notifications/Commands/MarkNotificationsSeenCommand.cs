using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Notifications.Commands;

/// <summary>Marks one of the signed-in user's notifications as read.</summary>
public sealed record MarkNotificationSeenCommand(Guid NotificationId) : ICommand;

internal sealed class MarkNotificationSeenCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UserNotification> notificationRepo) : ICommandHandler<MarkNotificationSeenCommand>
{
    public async Task<Result> Handle(
        MarkNotificationSeenCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return NotificationErrors.NotSignedIn;

        // The user id is part of the predicate rather than checked afterwards, so one
        // user cannot mark another's notification read — and gets the same 404 either way.
        var notification = await notificationRepo.FirstOrDefaultAsync(
            n => n.Id == request.NotificationId && n.UserId == userId,
            cancellationToken: cancellationToken);

        if (notification is null)
            return NotificationErrors.NotFound;

        if (notification.IsSeen)
            return Result.Success();

        notification.IsSeen = true;
        notificationRepo.Update(notification);

        return Result.Success();
    }
}

/// <summary>Marks every unread notification of the signed-in user as read.</summary>
public sealed record MarkAllNotificationsSeenCommand : ICommand<int>;

internal sealed class MarkAllNotificationsSeenCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UserNotification> notificationRepo)
    : ICommandHandler<MarkAllNotificationsSeenCommand, int>
{
    public async Task<Result<int>> Handle(
        MarkAllNotificationsSeenCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return NotificationErrors.NotSignedIn;

        // A single UPDATE. Nothing about the rows is needed here, so there is no reason
        // to load every unread notification just to set one flag on each.
        var marked = await notificationRepo.GetAll()
            .Where(n => n.UserId == userId && !n.IsSeen)
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.IsSeen, true), cancellationToken);

        return Result<int>.From(marked);
    }
}
