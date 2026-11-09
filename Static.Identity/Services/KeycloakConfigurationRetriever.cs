using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Static.Identity.Services;

/// <summary>
/// Retrieves Keycloak's OpenID configuration but takes the signing keys from a fixed
/// address instead of the one the discovery document advertises.
/// <para>
/// Keycloak stamps every URL in its discovery document with the hostname from
/// <c>KC_HOSTNAME</c>, including <c>jwks_uri</c>, and it does so even for a request that
/// arrived over the private network. An API container that reaches Keycloak at
/// <c>http://keycloak:8080</c> is therefore handed a public <c>jwks_uri</c> it usually
/// cannot resolve, so the key fetch fails, the handler ends up with no signing keys, and
/// every token is rejected with "signature key was not found" — while
/// <c>/auth/login</c> keeps working, because it never validates a token.
/// </para>
/// <para>
/// Keycloak can be told to behave (<c>KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true</c>), but that
/// setting lives in the deployment rather than in this repository, so nothing restores it
/// if the container is ever recreated without it. Deriving the key address from the
/// configured base URL removes the dependency entirely: keys are fetched over the same
/// private network the API already uses to call Keycloak, with no reliance on public DNS,
/// TLS or hairpin routing.
/// </para>
/// <para>
/// This narrows trust rather than widening it. The keys still come from the configured
/// Keycloak realm; the only change is that their address comes from configuration instead
/// of from a document field. Issuer and audience validation are untouched.
/// </para>
/// </summary>
internal sealed class KeycloakConfigurationRetriever(string jwksAddress)
    : IConfigurationRetriever<OpenIdConnectConfiguration>
{
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(
        string address, IDocumentRetriever retriever, CancellationToken cancel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentNullException.ThrowIfNull(retriever);

        var metadata      = await retriever.GetDocumentAsync(address, cancel);
        var configuration = OpenIdConnectConfiguration.Create(metadata);

        // Deliberately not configuration.JwksUri — see the class remarks.
        var keySetJson = await retriever.GetDocumentAsync(jwksAddress, cancel);
        var keySet     = new JsonWebKeySet(keySetJson);

        configuration.JsonWebKeySet = keySet;

        // SigningKeys is what the token handler actually reads.
        foreach (var key in keySet.GetSigningKeys())
            configuration.SigningKeys.Add(key);

        return configuration;
    }
}
