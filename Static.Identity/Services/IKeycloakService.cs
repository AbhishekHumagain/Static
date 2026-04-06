using Static.Identity.Models;

namespace Static.Identity.Services;

/// <summary>
/// OIDC operations against the Keycloak realm: login, logout, token refresh, and userinfo.
/// </summary>
public interface IKeycloakService
{
    /// <summary>Authenticate with username/password (resource-owner password grant).</summary>
    Task<TokenResponse> LoginAsync(string username, string password, CancellationToken ct = default);

    /// <summary>Revoke a session by invalidating the supplied refresh token.</summary>
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>Exchange a refresh token for a new access + refresh token pair.</summary>
    Task<TokenResponse> RefreshAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>Retrieve OpenID Connect user-info claims for a valid access token.</summary>
    Task<Dictionary<string, object>> GetUserInfoAsync(string accessToken, CancellationToken ct = default);
}
