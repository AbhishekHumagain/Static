using Static.API.Configurations;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Invitations.Commands;
using Static.Application.EndUser.Invitations.Queries;

namespace Static.API.Controllers.EndUser.Invitations;

/// <summary>
/// Redeeming a teacher invitation.
/// <para>
/// Necessarily anonymous — the invitee has no account yet. The invitation token is the
/// credential, so both endpoints are deliberately uninformative about why a token is
/// rejected: a caller must not be able to tell an unknown token from an expired, revoked
/// or already-used one and probe for live invitations.
/// </para>
/// </summary>
[AllowAnonymous]
[Route("api/invitations")]
public sealed class InvitationsController : ApiControllerBase
{
    /// <summary>
    /// Details of the invitation behind a token, so the acceptance page can show who it
    /// is for. Returns 404 for any token that cannot be redeemed.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [HttpGet("{token}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Preview(string token, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetInvitationByTokenQuery(token), ct);

        return result.Match<IActionResult>(
            preview => Ok(preview),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Redeem an invitation and create the teacher account. The email comes from the
    /// invitation, never the request, so a token cannot create an account for another
    /// address.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.Signup)]
    [HttpPost("{token}/accept")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Accept(
        string token, [FromBody] AcceptInvitationRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new AcceptTeacherInvitationCommand(
                token,
                request.Username,
                request.FirstName,
                request.LastName,
                request.Password), ct);

        return result.Match<IActionResult>(
            userId => StatusCode(StatusCodes.Status201Created, new { userId, role = "Teacher" }),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>Credentials and names chosen by the invitee.</summary>
/// <param name="Username">Sign-in name. Must be unique in the realm.</param>
/// <param name="FirstName">Given name, prefilled from the invitation.</param>
/// <param name="LastName">Family name, prefilled from the invitation.</param>
/// <param name="Password">Chosen password, at least 8 characters.</param>
public sealed record AcceptInvitationRequest(
    string Username,
    string FirstName,
    string LastName,
    string Password);
