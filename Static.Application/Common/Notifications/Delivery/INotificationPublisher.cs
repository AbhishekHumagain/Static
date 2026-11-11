namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Hands a notification to the delivery pipeline.
/// <para>
/// Publishing must never fail the operation that raised it: nobody should be unable to
/// change their password because a broker is down. Implementations therefore log and
/// swallow transport failures rather than throwing.
/// </para>
/// </summary>
public interface INotificationPublisher
{
    Task PublishAsync(NotificationMessage message, CancellationToken ct = default);

    /// <summary>
    /// Publishes to many recipients — one message each, so every recipient keeps an
    /// independent idempotency key and read state.
    /// </summary>
    Task PublishManyAsync(IEnumerable<NotificationMessage> messages, CancellationToken ct = default);
}
