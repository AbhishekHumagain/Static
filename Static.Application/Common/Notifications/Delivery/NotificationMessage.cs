using Static.Domain.Enums;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// One notification travelling through the queue.
/// <para>
/// <paramref name="MessageId"/> is the idempotency key and becomes the stored row's
/// primary key. Kafka delivers at least once, so a consumer can legitimately see the same
/// message twice — after a rebalance, or when an offset commit is lost. Keying the row on
/// the message means the second delivery collides with the first and is skipped, rather
/// than producing a duplicate in someone's bell.
/// </para>
/// </summary>
public sealed record NotificationMessage(
    Guid MessageId,
    Guid UserId,
    NotificationType Type,
    string Title,
    string? Message,
    string? Link,
    string? Payload,
    DateTime OccurredAt)
{
    /// <summary>Creates a message with a fresh idempotency key and timestamp.</summary>
    public static NotificationMessage For(
        Guid userId,
        NotificationType type,
        string title,
        string? message = null,
        string? link = null,
        string? payload = null) =>
        new(Guid.NewGuid(), userId, type, title, message, link, payload, DateTime.UtcNow);
}
