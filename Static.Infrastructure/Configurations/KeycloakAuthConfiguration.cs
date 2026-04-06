using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Static.Infrastructure.Configurations;

public static class KeycloakAuthConfiguration
{
    /// <summary>
    /// Named JWT Bearer scheme for Keycloak-issued tokens.
    /// Use on controllers/actions: [Authorize(AuthenticationSchemes = KeycloakAuthConfiguration.Scheme)]
    /// </summary>
    public const string Scheme = "Keycloak";

    /// <summary>
    /// Adds a JWT Bearer scheme that:
    ///   1. Validates tokens against Keycloak's JWKS (RS256, auto-discovery).
    ///   2. Extracts realm roles from the Keycloak-specific "realm_access.roles" claim
    ///      and maps them to standard ClaimTypes.Role so [Authorize(Roles = "...")] works.
    /// </summary>
    public static IServiceCollection AddKeycloakJwtBearer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Keycloak");
        var baseUrl = section["BaseUrl"];
        var realm = section["Realm"];
        var clientId = section["ClientId"];

        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(realm))
            return services;

        // Keycloak OIDC discovery:  {authority}/.well-known/openid-configuration
        var authority = $"{baseUrl}/realms/{realm}";

        services.AddAuthentication()
                .AddJwtBearer(Scheme, options =>
                {
                    options.Authority = authority;
                    options.RequireHttpsMetadata = false; // dev — Keycloak runs on HTTP

                    options.TokenValidationParameters = new()
                    {
                        ValidateIssuer = true,
                        ValidIssuer = authority,
                        // Keycloak puts the clientId in "azp" not "aud" by default in some configs;
                        // disable audience validation to stay flexible.
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero,
                        ValidateIssuerSigningKey = true,
                        // Role claim type must match what we inject below
                        RoleClaimType = ClaimTypes.Role,
                        NameClaimType = "preferred_username"
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            // Keycloak token structure:
                            // { "realm_access": { "roles": ["Student", "offline_access", ...] } }
                            MapKeycloakRolesToClaimsPrincipal(context, clientId);
                            return Task.CompletedTask;
                        }
                    };
                });

        return services;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static void MapKeycloakRolesToClaimsPrincipal(TokenValidatedContext context, string? clientId)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity) return;

        var payload = context.SecurityToken.UnsafeToString();

        // Parse the raw JWT payload
        JsonElement root;
        try
        {
            var parts = payload.Split('.');
            if (parts.Length < 2) return;
            var json = PadBase64(parts[1]);
            root = JsonDocument.Parse(Convert.FromBase64String(json)).RootElement;
        }
        catch { return; }

        // 1. Realm roles  →  e.g. ["Student", "Teacher", "offline_access"]
        if (root.TryGetProperty("realm_access", out var realmAccess) &&
            realmAccess.TryGetProperty("roles", out var realmRoles))
        {
            foreach (var role in realmRoles.EnumerateArray())
            {
                var roleName = role.GetString();
                if (!string.IsNullOrWhiteSpace(roleName))
                    identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
            }
        }

        // 2. Client roles  →  resource_access.{clientId}.roles
        if (!string.IsNullOrWhiteSpace(clientId) &&
            root.TryGetProperty("resource_access", out var resourceAccess) &&
            resourceAccess.TryGetProperty(clientId, out var clientAccess) &&
            clientAccess.TryGetProperty("roles", out var clientRoles))
        {
            foreach (var role in clientRoles.EnumerateArray())
            {
                var roleName = role.GetString();
                if (!string.IsNullOrWhiteSpace(roleName))
                    identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
            }
        }
    }

    private static string PadBase64(string base64)
    {
        base64 = base64.Replace('-', '+').Replace('_', '/');
        return (base64.Length % 4) switch
        {
            2 => base64 + "==",
            3 => base64 + "=",
            _ => base64
        };
    }
}
