using Microsoft.AspNetCore.SignalR;
using Static.API.Hubs;
using Static.Application.Common.Notifications.Delivery;

namespace Static.API.Services;

/// <summary>
/// Pushes notifications over SignalR.
/// <para>
/// Addressed with <c>Clients.User(...)</c> so all of a person's connections receive it,
/// and so a user with nothing open is simply a no-op rather than an error — the stored
/// notification is what they will see when they next load the app.
/// </para>
/// </summary>
internal sealed class SignalRRealtimeNotifier(
    IHubContext<NotificationHub> hub) : IRealtimeNotifier
{
    public Task NotifyAsync(Guid userId, RealtimeNotification notification, CancellationToken ct = default) =>
        hub.Clients
           .User(userId.ToString())
           .SendAsync(NotificationHub.NotificationEvent, notification, ct);
}
