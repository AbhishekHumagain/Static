using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Static.Identity.Options;
using Static.Identity.Services;

namespace Static.Identity.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Named JWT Bearer scheme for Keycloak-issued tokens.
    /// Use on controllers: [Authorize(AuthenticationSchemes = KeycloakScheme)]
    /// </summary>
    public const string KeycloakScheme = "Keycloak";

    /// <summary>
    /// Registers the Keycloak identity services:
    ///  - <see cref="IKeycloakService"/>  for OIDC token operations (login / logout / refresh / userinfo)
    ///  - <see cref="IKeycloakAdminService"/> for user management (create / delete / list users)
    ///  - A named JWT Bearer scheme ("Keycloak") that validates Keycloak-issued RS256 tokens and
    ///    maps realm/client roles to <see cref="ClaimTypes.Role"/> for [Authorize(Roles="...")] support.
    ///  - Sets "Keycloak" as the default authenticate, challenge, and forbid scheme so that
    ///    plain [Authorize] attributes work without specifying the scheme explicitly.
    /// </summary>
    /// <param name="isProduction">
    ///   When <c>true</c>, enforces HTTPS metadata on the JWT Bearer handler (security requirement).
    ///   Set to <c>false</c> only for local development where Keycloak runs without TLS.
    /// </param>
    public static IServiceCollection AddKeycloakIdentity(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isProduction = false)
    {
        // Bind options from appsettings "Keycloak" section
        services.Configure<KeycloakOptions>(configuration.GetSection(KeycloakOptions.Section));

        // Register typed HTTP clients — DI injects HttpClient + IOptions<KeycloakOptions>
        services.AddHttpClient<IKeycloakService, KeycloakService>();
        services.AddHttpClient<IKeycloakAdminService, KeycloakAdminService>();

        // JWT Bearer scheme for Keycloak token validation
        var section    = configuration.GetSection(KeycloakOptions.Section);
        var baseUrl    = section["BaseUrl"]?.TrimEnd('/');
        var publicUrl  = section["PublicBaseUrl"]?.TrimEnd('/');
        var realm      = section["Realm"];
        var clientId   = section["ClientId"];

        // Fail fast rather than silently skipping registration. Without the Keycloak
        // scheme, [Authorize] falls back to the legacy symmetric-key "Bearer" scheme,
        // which rejects every Keycloak token — so a deployment that forgets these two
        // variables comes up healthy and answers 401 to every authenticated request
        // while /auth/login keeps working. That is very hard to diagnose; a startup
        // failure is not.
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(baseUrl)) missing.Add($"{KeycloakOptions.Section}:BaseUrl");
        if (string.IsNullOrWhiteSpace(realm))   missing.Add($"{KeycloakOptions.Section}:Realm");

        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Keycloak authentication is not configured: {string.Join(" and ", missing)} "
                + "must be set (e.g. Keycloak__BaseUrl=http://keycloak:8080, Keycloak__Realm=static). "
                + "Without them no token can be validated and every authenticated request would fail.");

        var authority = $"{baseUrl}/realms/{realm}";

        // Keycloak stamps "iss" with the host it was reached on, so a deployment
        // where the API uses the private address and browsers use a public domain
        // produces two legitimate issuers. Accept both when PublicBaseUrl is set.
        var validIssuers = string.IsNullOrWhiteSpace(publicUrl) || publicUrl == baseUrl
            ? new[] { authority }
            : new[] { authority, $"{publicUrl}/realms/{realm}" };

        // Set "Keycloak" as the application-wide default scheme.
        // This means [Authorize] without an explicit scheme uses Keycloak JWT validation.
        // The legacy symmetric-key Bearer scheme (AddAuthService) remains registered
        // for backward compatibility but is no longer the default.
        services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = KeycloakScheme;
                    options.DefaultChallengeScheme    = KeycloakScheme;
                    options.DefaultForbidScheme       = KeycloakScheme;
                })
                .AddJwtBearer(KeycloakScheme, options =>
                {
                    options.Authority = authority;

                    // Security: require HTTPS when fetching Keycloak's signing keys.
                    // Defaults to on in production, but can be turned off with
                    // Keycloak__RequireHttpsMetadata=false when the API reaches
                    // Keycloak over a private Docker network (e.g. http://keycloak:8080),
                    // where the traffic never leaves the host.
                    var requireHttpsMetadata =
                        bool.TryParse(section["RequireHttpsMetadata"], out var requireHttps)
                            ? requireHttps
                            : isProduction;

                    options.RequireHttpsMetadata = requireHttpsMetadata;

                    // Signing keys come from the configured base URL rather than the
                    // jwks_uri in Keycloak's discovery document, which Keycloak stamps with
                    // its public hostname even for a private-network request. See
                    // KeycloakConfigurationRetriever for why that silently leaves the handler
                    // with no keys at all.
                    //
                    // Supplying a ConfigurationManager also takes over the HTTPS check the
                    // JWT handler would otherwise apply to the metadata address, so
                    // RequireHttpsMetadata is enforced here on the document retriever
                    // instead — same setting, same meaning.
                    options.ConfigurationManager =
                        new ConfigurationManager<OpenIdConnectConfiguration>(
                            $"{authority}/.well-known/openid-configuration",
                            new KeycloakConfigurationRetriever(
                                $"{authority}/protocol/openid-connect/certs"),
                            new HttpDocumentRetriever { RequireHttps = requireHttpsMetadata });

                    options.TokenValidationParameters = new()
                    {
                        ValidateIssuer           = true,
                        ValidIssuers             = validIssuers,
                        // Keycloak tokens carry "aud": "account" by default.
                        // We validate it explicitly to prevent token reuse across services.
                        ValidateAudience         = true,
                        ValidAudiences           = ["account", clientId ?? string.Empty],
                        ValidateLifetime         = true,
                        // Zero clock skew — tokens are short-lived; do not allow drift.
                        ClockSkew                = TimeSpan.Zero,
                        ValidateIssuerSigningKey = true,
                        // Map Keycloak claims to ASP.NET Core conventions
                        RoleClaimType            = ClaimTypes.Role,
                        NameClaimType            = "preferred_username"
                    };

                    options.Events = new JwtBearerEvents
                    {
                        // A browser cannot set an Authorization header on a WebSocket
                        // handshake, so SignalR sends the token as a query parameter
                        // instead. Accepted only for hub paths: allowing it everywhere
                        // would put access tokens into URLs, where they end up in proxy
                        // logs and browser history.
                        OnMessageReceived = context =>
                        {
                            var path = context.HttpContext.Request.Path;

                            if (path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase))
                            {
                                var token = context.Request.Query["access_token"].ToString();
                                if (!string.IsNullOrWhiteSpace(token))
                                    context.Token = token;
                            }

                            return Task.CompletedTask;
                        },

                        OnTokenValidated = context =>
                        {
                            MapKeycloakRoles(context, clientId);
                            return Task.CompletedTask;
                        },
                        // Security: log authentication failures for observability
                        OnAuthenticationFailed = context =>
                        {
                            var logger = context.HttpContext.RequestServices
                                .GetRequiredService<Microsoft.Extensions.Logging.ILogger<JwtBearerHandler>>();

                            // The configured values are logged alongside the error because
                            // the usual causes are configuration, not the token: an issuer
                            // the API does not accept, or signing keys it refused to fetch
                            // over plain HTTP. Without them the message alone is ambiguous.
                            logger.LogWarning(
                                "Keycloak JWT authentication failed: {Error} "
                                + "(authority: {Authority}, accepted issuers: {ValidIssuers}, "
                                + "RequireHttpsMetadata: {RequireHttpsMetadata})",
                                context.Exception.Message,
                                authority,
                                string.Join(", ", validIssuers),
                                requireHttpsMetadata);

                            return Task.CompletedTask;
                        }
                    };
                });

        // Logged once at startup so the settings behind a 401 can be read straight from
        // the deployment's own logs, without having to reproduce anything. Registered as
        // a hosted service rather than written into the request pipeline, because the API
        // wires UseAuthentication itself and never calls UseKeycloakIdentity.
        services.AddSingleton<IHostedService>(sp => new KeycloakConfigurationLogger(
            sp.GetRequiredService<ILoggerFactory>().CreateLogger("Static.Identity.Keycloak"),
            authority:            $"{baseUrl}/realms/{realm}",
            validIssuers:         validIssuers,
            clientId:             clientId,
            requireHttpsMetadata: section["RequireHttpsMetadata"] ?? "(unset — defaults to on in production)",
            jwksAddress:          $"{authority}/protocol/openid-connect/certs"));

        return services;
    }

    /// <summary>
    /// Writes the effective Keycloak authentication settings to the log at startup.
    /// </summary>
    private sealed class KeycloakConfigurationLogger(
        ILogger  logger,
        string   authority,
        string[] validIssuers,
        string?  clientId,
        string   requireHttpsMetadata,
        string   jwksAddress) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation(
                "Keycloak authentication active — authority: {Authority}, "
                + "accepted issuers: {ValidIssuers}, client: {ClientId}, "
                + "RequireHttpsMetadata: {RequireHttpsMetadata}, "
                + "signing keys: {JwksAddress}",
                authority,
                string.Join(", ", validIssuers),
                clientId,
                requireHttpsMetadata,
                jwksAddress);

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    /// <summary>
    /// Activates Authentication and Authorization middleware.
    /// Call inside <c>app.UseRouting()</c> … <c>app.MapControllers()</c>.
    /// </summary>
    public static IApplicationBuilder UseKeycloakIdentity(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Extracts Keycloak realm and client roles from the raw JWT payload
    /// and injects them as <see cref="ClaimTypes.Role"/> claims so standard
    /// [Authorize(Roles = "Student")] attributes work.
    /// </summary>
    private static void MapKeycloakRoles(TokenValidatedContext context, string? clientId)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity) return;

        JsonElement root;
        try
        {
            var parts = context.SecurityToken.UnsafeToString().Split('.');
            if (parts.Length < 2) return;
            var json = PadBase64(parts[1]);
            root = JsonDocument.Parse(Convert.FromBase64String(json)).RootElement;
        }
        catch { return; }

        // 1. Realm roles: { "realm_access": { "roles": ["Student", ...] } }
        if (root.TryGetProperty("realm_access", out var realmAccess) &&
            realmAccess.TryGetProperty("roles", out var realmRoles))
        {
            foreach (var role in realmRoles.EnumerateArray())
            {
                var name = role.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                    identity.AddClaim(new Claim(ClaimTypes.Role, name));
            }
        }

        // 2. Client roles: { "resource_access": { "<clientId>": { "roles": [...] } } }
        if (!string.IsNullOrWhiteSpace(clientId) &&
            root.TryGetProperty("resource_access", out var resourceAccess) &&
            resourceAccess.TryGetProperty(clientId, out var clientAccess) &&
            clientAccess.TryGetProperty("roles", out var clientRoles))
        {
            foreach (var role in clientRoles.EnumerateArray())
            {
                var name = role.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                    identity.AddClaim(new Claim(ClaimTypes.Role, name));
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
