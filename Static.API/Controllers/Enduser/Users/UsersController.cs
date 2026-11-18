using Static.API.Configurations;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Users.Commands;

namespace Static.API.Controllers.EndUser.Users;

/// <summary>
/// Public user registration. Creates the user in Keycloak and returns the new Keycloak
/// user ID, which also becomes the id of the matching local profile.
/// <para>
/// Students only. Teachers cannot self-register: a Teacher account can be created only by
/// redeeming an administrator's invitation (<c>POST /api/invitations/{token}/accept</c>)
/// or by an administrator directly (<c>POST /api-bo/users/teachers</c>). Do not add a
/// teacher endpoint here — this controller is anonymous, so it would let anyone grant
/// themselves a teaching role.
/// </para>
/// </summary>
[Route("api/users")]
public sealed class UsersController : ApiControllerBase
{
    /// <summary>
    /// Register a new student account.
    /// Assigns the "Student" realm role in Keycloak.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.Signup)]
    [HttpPost("students")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> RegisterStudent(
        [FromBody] RegisterStudentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new RegisterStudentCommand(
                request.Username,
                request.Email,
                request.FirstName,
                request.LastName,
                request.Password), ct);

        return result.Match<IActionResult>(
            userId => CreatedAtAction(
                nameof(RegisterStudent),
                new { userId },
                new { userId, role = "Student" }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>Details for a new student account.</summary>
/// <param name="Username">Sign-in name. Must be unique in the realm.</param>
/// <param name="Email">Email address. Must be unique in the realm.</param>
/// <param name="FirstName">Given name.</param>
/// <param name="LastName">Family name.</param>
/// <param name="Password">Chosen password.</param>
public sealed record RegisterStudentRequest(
    string Username,
    string Email,
    string FirstName,
    string LastName,
    string Password);
