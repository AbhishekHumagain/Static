namespace Static.Identity.Services;

/// <summary>
/// Admin-level operations against the Keycloak Admin REST API:
/// user creation, role assignment, and user management.
/// </summary>
public interface IKeycloakAdminService
{
    /// <summary>
    /// Creates a new user in the configured realm and assigns the given realm role.
    /// Returns the Keycloak user ID (UUID).
    /// </summary>
    Task<string> CreateUserAsync(
        string username,
        string email,
        string firstName,
        string lastName,
        string password,
        string roleName,
        CancellationToken ct = default);

    /// <summary>Returns a raw list of all users in the realm.</summary>
    Task<IReadOnlyList<Dictionary<string, object>>> GetUsersAsync(CancellationToken ct = default);

    /// <summary>
    /// Finds users whose username, first name, last name or email contains
    /// <paramref name="term"/> (case-insensitive), returning at most <paramref name="max"/>.
    /// </summary>
    Task<IReadOnlyList<KeycloakUserSummary>> SearchUsersAsync(
        string term, int max, CancellationToken ct = default);

    /// <summary>Permanently deletes a user by their Keycloak user ID.</summary>
    Task DeleteUserAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Whether the realm already has a user with this email. Used before issuing an
    /// invitation, so an address that already has an account is refused up front
    /// instead of failing when the invitee tries to redeem it.
    /// </summary>
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);

    /// <summary>
    /// Updates a user's profile fields in Keycloak. Null values are left unchanged.
    /// <para>
    /// The name is mirrored here as well as locally because access tokens carry
    /// <c>given_name</c>/<c>family_name</c>, and the UI reads them from the token — a
    /// local-only change would appear to revert on the next sign-in.
    /// </para>
    /// </summary>
    Task UpdateUserAsync(
        string userId,
        string? firstName = null,
        string? lastName = null,
        string? email = null,
        CancellationToken ct = default);

    /// <summary>Replaces a user's password. The caller must have verified their identity first.</summary>
    Task SetPasswordAsync(string userId, string newPassword, CancellationToken ct = default);
}

/// <summary>The identifying fields of a realm user, as returned by a user search.</summary>
public sealed record KeycloakUserSummary(
    Guid Id,
    string Username,
    string? Email,
    string? FirstName,
    string? LastName);
