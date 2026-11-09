using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.API.Filter;
using Static.Application.Backoffice.Users.Commands;
using Static.Application.EndUser.Users.Commands;
using Static.Application.Backoffice.Users.Queries;
using Static.Helper.Constants.EnumCollections;
using Static.Identity.Extensions;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Backoffice.Users;

/// <summary>
/// Back-office user management: list and delete Keycloak users.
/// Restricted to SuperAdmin only.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api-bo/users")]
public sealed class BoUsersController : ApiBoControllerBase
{
    /// <summary>
    /// List all users in the Keycloak realm.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpGet]
    [PermissionRole("read:users", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetUsers(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetUsersQuery(), ct);

        return result.Match<IActionResult>(
            users => Ok(new { data = users, total = users.Count }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Create a teacher account directly, without an invitation.
    /// <para>
    /// The counterpart to inviting someone: use this when the administrator is setting the
    /// password themselves (for example onboarding in person). Teachers have no
    /// self-registration route, so this and invitation redemption are the only two ways a
    /// Teacher account comes into existence.
    /// </para>
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpPost("teachers")]
    [PermissionRole("create:teacher", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> CreateTeacher(
        [FromBody] CreateTeacherRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new RegisterTeacherCommand(
                request.Username,
                request.Email,
                request.FirstName,
                request.LastName,
                request.Password), ct);

        return result.Match<IActionResult>(
            userId => StatusCode(StatusCodes.Status201Created, new { userId, role = "Teacher" }),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Permanently delete a user from Keycloak.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpDelete("{userId}")]
    [PermissionRole("delete:user", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteUserCommand(userId), ct);

        return result.Match<IActionResult>(
            NoContent,
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>Details for a teacher account created directly by an administrator.</summary>
/// <param name="Username">Sign-in name. Must be unique in the realm.</param>
/// <param name="Email">Email address. Must be unique in the realm.</param>
/// <param name="FirstName">Given name.</param>
/// <param name="LastName">Family name.</param>
/// <param name="Password">Initial password, set by the administrator.</param>
public sealed record CreateTeacherRequest(
    string Username,
    string Email,
    string FirstName,
    string LastName,
    string Password);
