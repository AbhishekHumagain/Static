using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Auth.Commands;
using Static.Application.EndUser.Auth.Queries;

namespace Static.API.Controllers.EndUser.Auth;

/// <summary>
/// Authentication endpoints: login, logout, token refresh, and user-info.
/// All operations are delegated to the Keycloak identity provider via MediatR commands/queries.
/// </summary>
[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    /// <summary>
    /// Authenticate with username and password.
    /// Returns Keycloak access + refresh tokens on success.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new LoginCommand(request.Username, request.Password), ct);

        return result.Match<IActionResult>(
            token  => Ok(token),
            error  => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Revoke the current session by invalidating the refresh token.
    /// </summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new LogoutCommand(request.RefreshToken), ct);

        return result.Match<IActionResult>(
            ()    => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Exchange a refresh token for a new access + refresh token pair.
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new RefreshTokenCommand(request.RefreshToken), ct);

        return result.Match<IActionResult>(
            token => Ok(token),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Retrieve OpenID Connect user-info claims using the caller's Bearer token.
    /// </summary>
    [HttpGet("userinfo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UserInfo(CancellationToken ct)
    {
        var authHeader = HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Unauthorized(new { message = "Bearer token required." });

        var accessToken = authHeader["Bearer ".Length..];

        var result = await Mediator.Send(new GetUserInfoQuery(accessToken), ct);

        return result.Match<IActionResult>(
            info  => Ok(info),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ─────────────────────────────────────────────────────────────
public sealed record LoginRequest(string Username, string Password);
public sealed record LogoutRequest(string RefreshToken);
public sealed record RefreshRequest(string RefreshToken);
