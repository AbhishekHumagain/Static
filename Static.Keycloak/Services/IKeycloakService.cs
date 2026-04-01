using Static.Keycloak.Models;

namespace Static.Keycloak.Services;

public interface IKeycloakService
{
    Task<TokenResponse> LoginAsync(string username, string password, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
    Task<TokenResponse> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task<Dictionary<string, object>> GetUserInfoAsync(string accessToken, CancellationToken ct = default);
}
