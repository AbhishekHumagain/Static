using Static.Helper.Constants;

namespace Static.Application.EndUser.Auth;

/// <summary>
/// Which addresses a sign-in may send the user back to.
/// <para>
/// The redirect address is where the identity provider delivers the authorization code.
/// If a caller could name any address, a crafted sign-in link would deliver the victim's
/// code to the attacker's site. Only this application's own web origins — the same list
/// CORS allows — are accepted.
/// </para>
/// </summary>
internal static class RedirectUriRules
{
    public const string NotAllowedMessage = "redirect_uri is not an address of this application.";

    public static bool IsAllowed(string? redirectUri)
    {
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return false;

        var origin = uri.GetLeftPart(UriPartial.Authority);

        return (StaticConstants.WhitelistedDomains ?? [])
            .Any(allowed => string.Equals(allowed.TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase));
    }
}
