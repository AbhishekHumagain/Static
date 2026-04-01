using Microsoft.AspNetCore.Mvc;
using Static.Keycloak.Models;
using Static.Keycloak.Services;

namespace Static.Keycloak.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController(IKeycloakService keycloakService, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>
    /// Authenticate with username and password. Returns Keycloak tokens.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        try
        {
            var token = await keycloakService.LoginAsync(request.Username, request.Password, ct);
            return Ok(token);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Login failed for user {Username}", request.Username);
            return Unauthorized(new { message = "Invalid credentials." });
        }
    }

    /// <summary>
    /// Revoke the session by invalidating the refresh token.
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        try
        {
            await keycloakService.LogoutAsync(request.RefreshToken, ct);
            return NoContent();
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Logout failed");
            return BadRequest(new { message = "Logout failed." });
        }
    }

    /// <summary>
    /// Exchange a refresh token for a new access token.
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        try
        {
            var token = await keycloakService.RefreshAsync(request.RefreshToken, ct);
            return Ok(token);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Token refresh failed");
            return Unauthorized(new { message = "Invalid or expired refresh token." });
        }
    }

    /// <summary>
    /// Retrieve user info from Keycloak using the caller's Bearer token.
    /// </summary>
    [HttpGet("userinfo")]
    public async Task<IActionResult> UserInfo(CancellationToken ct)
    {
        var authHeader = HttpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Unauthorized(new { message = "Bearer token required." });

        var accessToken = authHeader["Bearer ".Length..];

        try
        {
            var userInfo = await keycloakService.GetUserInfoAsync(accessToken, ct);
            return Ok(userInfo);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "UserInfo request failed");
            return Unauthorized(new { message = "Invalid or expired access token." });
        }
    }
}
