using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Notifications.Commands;
using Static.Application.EndUser.Notifications.Queries;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.EndUser.Notifications;

/// <summary>
/// The signed-in user's own notifications.
/// <para>
/// Every endpoint is scoped to the caller's id from the access token; none accepts a user
/// id, so one user cannot read or alter another's notifications. Live updates arrive over
/// the SignalR hub at <c>/hubs/notifications</c>; these endpoints cover the initial load
/// and read state.
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/notifications")]
public sealed class NotificationsController : ApiControllerBase
{
    /// <summary>List your notifications, newest first, with the total and unread count.</summary>
    /// <param name="unreadOnly">Only unread notifications.</param>
    /// <param name="skip">Rows to skip.</param>
    /// <param name="take">Page size. Capped at 100.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(
        [FromQuery] bool unreadOnly,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken ct = default)
    {
        var result = await Mediator.Send(new GetMyNotificationsQuery(unreadOnly, skip, take), ct);

        return result.Match<IActionResult>(
            page  => Ok(page),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Mark one notification as read.</summary>
    [HttpPost("{notificationId:guid}/seen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkSeen(Guid notificationId, CancellationToken ct)
    {
        var result = await Mediator.Send(new MarkNotificationSeenCommand(notificationId), ct);

        return result.Match<IActionResult>(
            NoContent,
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Mark every unread notification as read. Returns how many changed.</summary>
    [HttpPost("seen")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllSeen(CancellationToken ct)
    {
        var result = await Mediator.Send(new MarkAllNotificationsSeenCommand(), ct);

        return result.Match<IActionResult>(
            count => Ok(new { updated = count }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}
