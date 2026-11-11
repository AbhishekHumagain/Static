namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Turns a queued message into a stored notification and attempts delivery.
/// <para>
/// Called by whatever consumes the queue. Kept separate from the transport so the same
/// logic runs whether a message arrived through Kafka or was dispatched in-process.
/// </para>
/// </summary>
public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationMessage message, CancellationToken ct = default);
}
