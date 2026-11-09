using Static.UserSession.CurrentUser;

namespace Static.Application.Common.CurrentUserService;

/// <summary>
/// Reads the sign-in username out of the access token.
/// </summary>
public static class CurrentUserUsernameExtensions
{
    /// <summary>
    /// The user's Keycloak username, or null when the token does not carry one.
    /// <para>
    /// <see cref="UserSession.CurrentUser.Service.ICurrentUserService.UserName"/> cannot be
    /// used for this: it looks for a claim of type <c>ClaimTypes.Name</c>, while Keycloak
    /// issues the username as <c>preferred_username</c>. Setting <c>NameClaimType</c> on the
    /// JWT handler changes which claim backs <c>identity.Name</c>, not the claim's own type,
    /// so that property returns "Unknown" — which silently broke password verification,
    /// since it signs in as whatever name it is given.
    /// </para>
    /// </summary>
    public static string? Username(this ICurrentUserService currentUser)
    {
        if (currentUser.TryGetClaimValue("preferred_username", out var preferred) &&
            !string.IsNullOrWhiteSpace(preferred))
            return preferred;

        // Fall back to the conventional claim, in case a different provider is ever used.
        var name = currentUser.UserName;
        return string.IsNullOrWhiteSpace(name) || name == Constants.Unknown ? null : name;
    }
}
