using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Hubs;

/// <summary>
/// Carries notifications to a user's open browser sessions.
/// <para>
/// There are no client-callable methods: the hub exists so the server can push. Clients
/// receive <c>notification</c> messages and nothing else, which keeps the attack surface
/// to the connection itself.
/// </para>
/// <para>
/// Delivery is addressed by user rather than by connection, so every tab and device a
/// person has open is updated together. SignalR's default user identifier is the
/// <c>ClaimTypes.NameIdentifier</c> claim, which for a Keycloak token is <c>sub</c> — the
/// same id used everywhere else as the user's primary key.
/// </para>
/// <para>
/// This replaces the inherited <c>UserNotificationSocket</c> table, which tracked socket
/// ids by hand and was never written to. SignalR maintains that mapping itself.
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
public sealed class NotificationHub : Hub
{
    /// <summary>The message name clients subscribe to.</summary>
    public const string NotificationEvent = "notification";
}
