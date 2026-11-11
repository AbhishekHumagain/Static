using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Static.Application.Common.Email;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.EntityFrameworkCore.UnitOfWork;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Stores a notification, then attempts the push and the email.
/// <para>
/// Order matters. The row is written first and committed, so the notification survives
/// whatever happens next; push and email are best-effort on top. A browser that is closed
/// or a mail server that is refusing connections costs the user a nudge, never the
/// notification itself.
/// </para>
/// </summary>
internal sealed class NotificationDispatcher(
    IGenericRepository<UserNotification> notificationRepo,
    IGenericRepository<User> userRepo,
    IRealtimeNotifier realtime,
    IEmailSender emailSender,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    public async Task DispatchAsync(NotificationMessage message, CancellationToken ct = default)
    {
        // At-least-once delivery means this can be a repeat. The message id is the row's
        // primary key, so an existing row is proof it was already handled.
        if (await notificationRepo.AnyAsync(n => n.Id == message.MessageId, ct))
        {
            logger.LogDebug("Notification {MessageId} already handled; skipping.", message.MessageId);
            return;
        }

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == message.UserId, asNoTracking: true, cancellationToken: ct);

        if (user is null)
        {
            // Nothing to deliver to and nothing to store against. Dropped deliberately so
            // the consumer can commit the offset instead of retrying forever.
            logger.LogWarning(
                "Notification {MessageId} is for unknown user {UserId}; dropping.",
                message.MessageId, message.UserId);
            return;
        }

        var notification = new UserNotification
        {
            Id      = message.MessageId,
            UserId  = message.UserId,
            Type    = message.Type,
            Title   = message.Title,
            Message = message.Message,
            Link    = message.Link,
            Payload = message.Payload,
            IsSeen  = false
        };

        await notificationRepo.InsertAsync(notification, ct);
        await unitOfWork.CommitAsync(ct);

        await PushAsync(user, notification, ct);
        await EmailAsync(user, notification, ct);
    }

    private async Task PushAsync(User user, UserNotification notification, CancellationToken ct)
    {
        if (!user.IsPushNotificationEnabled) return;

        try
        {
            var unread = await notificationRepo.CountAsync(
                n => n.UserId == user.Id && !n.IsSeen, ct);

            await realtime.NotifyAsync(
                user.Id,
                new RealtimeNotification(
                    notification.Id,
                    notification.Type.ToString(),
                    notification.Title,
                    notification.Message,
                    notification.Link,
                    clock.Now,
                    unread),
                ct);
        }
        catch (Exception ex)
        {
            // The stored row is the source of truth; a failed push is not worth a retry
            // of the whole message, which would risk duplicating the email.
            logger.LogWarning(ex,
                "Could not push notification {Id} to user {UserId}.", notification.Id, user.Id);
        }
    }

    private async Task EmailAsync(User user, UserNotification notification, CancellationToken ct)
    {
        // Security notices ignore the preference: muting them would remove the only signal
        // that an account has been tampered with.
        var isSecurityNotice = notification.Type.IsSecurityNotice();

        if (!isSecurityNotice && !user.IsEmailNotificationEnabled) return;

        if (string.IsNullOrWhiteSpace(user.EmailAddress)) return;

        try
        {
            var delivery = await emailSender.SendAsync(
                NotificationEmail.Build(user, notification), ct);

            if (!delivery.Delivered)
            {
                logger.LogInformation(
                    "Notification {Id} was not emailed: {Detail}", notification.Id, delivery.Detail);
                return;
            }

            // Stamped so a replay of this message cannot send a second copy.
            var stored = await notificationRepo.FirstOrDefaultAsync(
                n => n.Id == notification.Id, cancellationToken: ct);

            if (stored is not null)
            {
                stored.EmailSentAt = clock.Now;
                notificationRepo.Update(stored);
                await unitOfWork.CommitAsync(ct);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Could not email notification {Id} to user {UserId}.", notification.Id, user.Id);
        }
    }
}
