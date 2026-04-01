using Static.Keycloak.Models;

namespace Static.Keycloak.Services;

public interface IKeycloakAdminService
{
    /// <summary>Creates a user in Keycloak and assigns the given realm role.</summary>
    Task<string> CreateUserAsync(RegisterUserRequest request, string roleName, CancellationToken ct = default);

    /// <summary>Returns all users in the realm.</summary>
    Task<IReadOnlyList<Dictionary<string, object>>> GetUsersAsync(CancellationToken ct = default);

    /// <summary>Deletes a user by Keycloak user id.</summary>
    Task DeleteUserAsync(string userId, CancellationToken ct = default);
}
