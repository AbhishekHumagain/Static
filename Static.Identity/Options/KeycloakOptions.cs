namespace Static.Identity.Options;

public sealed class KeycloakOptions
{
    public const string Section = "Keycloak";

    /// <summary>Keycloak base URL, e.g. http://localhost:8080</summary>
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>
    /// Public Keycloak base URL, when it differs from <see cref="BaseUrl"/>.
    /// <para>
    /// Keycloak stamps the <c>iss</c> claim with the host it was reached on. If the
    /// API talks to it over the private network (http://keycloak:8080) but browsers
    /// reach it through a public domain (https://auth.example.com), tokens may carry
    /// either issuer. Set this so both are accepted; leave it empty when there is
    /// only one address.
    /// </para>
    /// </summary>
    public string PublicBaseUrl { get; init; } = string.Empty;

    /// <summary>
    /// Whether the JWT handler must use HTTPS to fetch Keycloak's signing keys.
    /// <para>
    /// Defaults to on in production. Set to <c>false</c> when the API reaches
    /// Keycloak over a private Docker network on plain HTTP — otherwise the
    /// handler refuses to load the signing keys and <em>every</em> authenticated
    /// request fails with 401 while login still succeeds.
    /// </para>
    /// </summary>
    public bool? RequireHttpsMetadata { get; init; }

    /// <summary>Target realm for end-users, e.g. "static"</summary>
    public string Realm { get; init; } = string.Empty;

    /// <summary>OIDC client ID registered in the realm</summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>OIDC client secret</summary>
    public string ClientSecret { get; init; } = string.Empty;

    /// <summary>Keycloak admin username (master realm)</summary>
    public string AdminUsername { get; init; } = "admin";

    /// <summary>Keycloak admin password (master realm)</summary>
    public string AdminPassword { get; init; } = "admin";
}
