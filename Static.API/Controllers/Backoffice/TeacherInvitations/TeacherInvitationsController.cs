using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.API.Filter;
using Static.Application.Backoffice.TeacherInvitations.Commands;
using Static.Application.Backoffice.TeacherInvitations.Queries;
using Static.Domain.Enums;
using Static.Helper.Constants.EnumCollections;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Backoffice.TeacherInvitations;

/// <summary>
/// Teacher invitations: issue, list, resend and revoke.
/// <para>
/// Teachers cannot register themselves. An invitation issued here is the only route to a
/// Teacher account, so every endpoint is restricted to SuperAdmin.
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api-bo/teacher-invitations")]
public sealed class TeacherInvitationsController : ApiBoControllerBase
{
    /// <summary>
    /// Invite someone to create a teacher account and email them a single-use link.
    /// Accessible by: SuperAdmin.
    /// </summary>
    /// <remarks>
    /// The response carries the acceptance link as well, so the invitation still works
    /// when email is not configured or delivery fails — check <c>emailSent</c>.
    /// </remarks>
    [HttpPost]
    [PermissionRole("create:teacher-invitation", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTeacherInvitationRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new CreateTeacherInvitationCommand(
                request.Email,
                request.FirstName,
                request.LastName,
                request.Note), ct);

        return result.Match<IActionResult>(
            issued => StatusCode(StatusCodes.Status201Created, issued),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// List invitations, newest first. Accessible by: SuperAdmin.
    /// </summary>
    /// <param name="status">Restrict to Pending, Accepted or Revoked.</param>
    /// <param name="onlyExpired">Only pending invitations that have passed their expiry.</param>
    /// <param name="search">Match on email or name.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [PermissionRole("read:teacher-invitations", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] TeacherInvitationStatus? status,
        [FromQuery] bool onlyExpired,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var result = await Mediator.Send(
            new GetTeacherInvitationsQuery(status, onlyExpired, search), ct);

        return result.Match<IActionResult>(
            invitations => Ok(new { data = invitations, total = invitations.Count }),
            error       => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Send a pending invitation again. Issues a fresh token and expiry, which
    /// invalidates any earlier link. Accessible by: SuperAdmin.
    /// </summary>
    [HttpPost("{invitationId:guid}/resend")]
    [PermissionRole("update:teacher-invitation", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resend(Guid invitationId, CancellationToken ct)
    {
        var result = await Mediator.Send(new ResendTeacherInvitationCommand(invitationId), ct);

        return result.Match<IActionResult>(
            Ok,
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Withdraw a pending invitation so its link stops working. Accessible by: SuperAdmin.
    /// </summary>
    [HttpPost("{invitationId:guid}/revoke")]
    [PermissionRole("update:teacher-invitation", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Revoke(Guid invitationId, CancellationToken ct)
    {
        var result = await Mediator.Send(new RevokeTeacherInvitationCommand(invitationId), ct);

        return result.Match<IActionResult>(
            NoContent,
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>Who to invite as a teacher.</summary>
/// <param name="Email">Recipient. Becomes the account's email address.</param>
/// <param name="FirstName">Optional, prefilled on the acceptance form.</param>
/// <param name="LastName">Optional, prefilled on the acceptance form.</param>
/// <param name="Note">Optional note for the admin list.</param>
public sealed record CreateTeacherInvitationRequest(
    string Email,
    string? FirstName,
    string? LastName,
    string? Note);
