namespace Static.Application.Common.Notifications.Delivery;

/// <summary>
/// Pushes a notification to a user's open browser sessions.
/// <para>
/// Implemented in the API layer, where the SignalR hub lives; declared here so the
/// dispatcher does not depend on the transport. A user with nothing open is not an error —
/// the stored row is what they will see next time.
/// </para>
/// </summary>
public interface IRealtimeNotifier
{
    Task NotifyAsync(Guid userId, RealtimeNotification notification, CancellationToken ct = default);
}

/// <summary>What the browser receives. Deliberately flat and small.</summary>
public sealed record RealtimeNotification(
    Guid Id,
    string Type,
    string Title,
    string? Message,
    string? Link,
    DateTime CreatedAt,
    int UnreadCount);
