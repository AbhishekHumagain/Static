using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Static.Identity.Options;

namespace Static.Identity.Services;

/// <summary>
/// Communicates with the Keycloak Admin REST API using a short-lived master-realm admin token.
/// </summary>
internal sealed class KeycloakAdminService(
    HttpClient httpClient,
    IOptions<KeycloakOptions> options,
    ILogger<KeycloakAdminService> logger) : IKeycloakAdminService
{
    private readonly KeycloakOptions _opt = options.Value;

    // ── Endpoints ─────────────────────────────────────────────────────────────

    private string AdminTokenEndpoint =>
        $"{_opt.BaseUrl}/realms/master/protocol/openid-connect/token";

    private string UsersEndpoint =>
        $"{_opt.BaseUrl}/admin/realms/{_opt.Realm}/users";

    private string RolesEndpoint =>
        $"{_opt.BaseUrl}/admin/realms/{_opt.Realm}/roles";

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<string> CreateUserAsync(
        string username, string email, string firstName, string lastName,
        string password, string roleName, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);

        var userId = await CreateKeycloakUserAsync(token, username, email, firstName, lastName, ct);

        try
        {
            await ApplyPasswordAsync(token, userId, password, ct);

            var role = await GetRealmRoleAsync(token, roleName, ct);
            await AssignRoleAsync(token, userId, role, ct);
        }
        catch (Exception ex)
        {
            // Keycloak has no transaction across these calls. Left as it is, the account
            // would exist with no password or no role: unusable, and holding the username
            // so that trying again fails with "already exists". Remove it, so the caller's
            // error means "nothing was created" and a retry can succeed.
            logger.LogWarning(ex,
                "Creating Keycloak user '{Username}' failed after the account was made; removing it.", username);

            await RemoveHalfCreatedUserAsync(token, userId, username);
            throw;
        }

        logger.LogInformation(
            "Created Keycloak user '{Username}' with role '{Role}' (id={UserId})",
            username, roleName, userId);

        return userId;
    }

    public async Task<IReadOnlyList<Dictionary<string, object>>> GetUsersAsync(CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        using var req = BuildGet(UsersEndpoint, token);
        var res = await httpClient.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        var json = await res.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<List<Dictionary<string, object>>>(json) ?? [];
    }

    public async Task<IReadOnlyList<KeycloakUserSummary>> SearchUsersAsync(
        string term, int max, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        // Keycloak's `search` covers username, first name, last name and email, but matches
        // from the start of the value unless each word is wrapped in asterisks.
        var words   = term.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var pattern = string.Join(' ', words.Select(word => $"*{word.Trim('*')}*"));
        var url = $"{UsersEndpoint}?search={Uri.EscapeDataString(pattern)}&max={max}&briefRepresentation=true";
        using var req = BuildGet(url, token);
        var res = await httpClient.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var users = new List<KeycloakUserSummary>();
        foreach (var user in doc.RootElement.EnumerateArray())
        {
            if (!user.TryGetProperty("id", out var id) || !Guid.TryParse(id.GetString(), out var userId))
                continue;

            users.Add(new KeycloakUserSummary(
                userId,
                Text(user, "username") ?? string.Empty,
                Text(user, "email"),
                Text(user, "firstName"),
                Text(user, "lastName")));
        }
        return users;

        static string? Text(JsonElement user, string name) =>
            user.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    /// <summary>
    /// Best effort, and deliberately not tied to the request's cancellation: a client that
    /// has gone away is exactly when the clean-up still has to happen.
    /// </summary>
    private async Task RemoveHalfCreatedUserAsync(string token, string userId, string username)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Delete, $"{UsersEndpoint}/{Uri.EscapeDataString(userId)}");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            (await httpClient.SendAsync(req, CancellationToken.None)).EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Could not remove half-created Keycloak user '{Username}' ({UserId}); it must be deleted by hand.",
                username, userId);
        }
    }

    public async Task DeleteUserAsync(string userId, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        // Escaped: the id arrives from a route value and becomes part of an admin URL.
        using var req = new HttpRequestMessage(HttpMethod.Delete, $"{UsersEndpoint}/{Uri.EscapeDataString(userId)}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var res = await httpClient.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);

        // exact=true so "a@b.com" does not match "aa@b.com"; briefRepresentation keeps
        // the payload small since only the count matters here.
        var url = $"{UsersEndpoint}?email={Uri.EscapeDataString(email)}&exact=true&briefRepresentation=true";

        using var req = BuildGet(url, token);
        var res = await httpClient.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetArrayLength() > 0;
    }

    public async Task UpdateUserAsync(
        string userId,
        string? firstName = null,
        string? lastName = null,
        string? email = null,
        CancellationToken ct = default)
    {
        // Keycloak's user update is a merge, but only over the keys present in the body,
        // so omitted fields are left alone rather than cleared.
        var payload = new Dictionary<string, object>();
        if (firstName is not null) payload["firstName"] = firstName;
        if (lastName  is not null) payload["lastName"]  = lastName;
        if (email     is not null) payload["email"]     = email;

        if (payload.Count == 0) return;

        var token = await GetAdminTokenAsync(ct);

        using var request = new HttpRequestMessage(HttpMethod.Put, $"{UsersEndpoint}/{userId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var res = await httpClient.SendAsync(request, ct);

        if (res.StatusCode == HttpStatusCode.Conflict)
            throw new InvalidOperationException("That email address is already in use.");

        res.EnsureSuccessStatusCode();

        logger.LogInformation("Updated Keycloak profile for user {UserId}", userId);
    }

    public async Task SetPasswordAsync(string userId, string newPassword, CancellationToken ct = default)
    {
        var token = await GetAdminTokenAsync(ct);
        await ApplyPasswordAsync(token, userId, newPassword, ct);

        logger.LogInformation("Reset password for Keycloak user {UserId}", userId);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<string> GetAdminTokenAsync(CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"]  = "admin-cli",
            ["username"]   = _opt.AdminUsername,
            ["password"]   = _opt.AdminPassword
        };

        var res = await httpClient.PostAsync(AdminTokenEndpoint, new FormUrlEncodedContent(form), ct);
        res.EnsureSuccessStatusCode();

        var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("access_token").GetString()
               ?? throw new InvalidOperationException("Could not obtain admin token from Keycloak.");
    }

    private async Task<string> CreateKeycloakUserAsync(
        string token, string username, string email,
        string firstName, string lastName, CancellationToken ct)
    {
        var payload = new
        {
            username,
            email,
            firstName,
            lastName,
            enabled = true
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, UsersEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var res = await httpClient.SendAsync(request, ct);

        if (res.StatusCode == HttpStatusCode.Conflict)
            throw new InvalidOperationException($"User '{username}' already exists in Keycloak.");

        res.EnsureSuccessStatusCode();

        // Keycloak returns the new user id in the Location header
        var location = res.Headers.Location?.ToString()
                       ?? throw new InvalidOperationException(
                           "Keycloak did not return a Location header after user creation.");

        return location.Split('/').Last();
    }

    private async Task ApplyPasswordAsync(string token, string userId, string password, CancellationToken ct)
    {
        var payload = new { type = "password", value = password, temporary = false };
        var url = $"{UsersEndpoint}/{userId}/reset-password";

        using var request = new HttpRequestMessage(HttpMethod.Put, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var res = await httpClient.SendAsync(request, ct);
        res.EnsureSuccessStatusCode();
    }

    private async Task<JsonElement> GetRealmRoleAsync(string token, string roleName, CancellationToken ct)
    {
        using var req = BuildGet($"{RolesEndpoint}/{roleName}", token);
        var res = await httpClient.SendAsync(req, ct);

        if (res.StatusCode == HttpStatusCode.NotFound)
            throw new InvalidOperationException(
                $"Realm role '{roleName}' does not exist. Create it in the Keycloak Admin UI first.");

        res.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement;
    }

    private async Task AssignRoleAsync(string token, string userId, JsonElement role, CancellationToken ct)
    {
        var url = $"{UsersEndpoint}/{userId}/role-mappings/realm";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new[] { role }), Encoding.UTF8, "application/json");

        var res = await httpClient.SendAsync(request, ct);
        res.EnsureSuccessStatusCode();
    }

    private static HttpRequestMessage BuildGet(string url, string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }
}
