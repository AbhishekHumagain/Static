using Static.Domain.Entities;
using Static.Helper.Constants;

namespace Static.Application.EndUser.Profile;

/// <summary>The signed-in user's own profile.</summary>
public sealed record ProfileDto(
    Guid UserId,
    string Username,
    string Email,
    string? FirstName,
    string? LastName,
    string FullName,
    string? NickName,
    string? PhoneNumber,
    string? PhotoUrl,
    string Role,
    string Localization,
    bool IsEmailNotificationEnabled,
    bool IsPushNotificationEnabled,
    bool TwoFactorEnabled,
    bool IsEmailConfirmed)
{
    public static ProfileDto From(User user, string username)
    {
        var (first, last) = SplitName(user.FullName);

        return new ProfileDto(
            user.Id,
            username,
            user.EmailAddress,
            first,
            last,
            user.FullName,
            user.NickName,
            user.PhoneNumber,
            user.PhotoUrl,
            user.Role.ToString(),
            user.Localization.ToString(),
            user.IsEmailNotificationEnabled,
            user.IsPushNotificationEnabled,
            user.TwoFactorEnabled,
            user.IsEmailConfirmed);
    }

    /// <summary>
    /// A profile for a user who has no local row yet, built from their token.
    /// <para>
    /// The row is normally created when they sign in, but the page must still render for
    /// anyone who predates that or whose sync was skipped. The first save creates the row.
    /// </para>
    /// </summary>
    public static ProfileDto FromClaims(Guid userId, string username, string email, string fullName, string role)
    {
        var (first, last) = SplitName(fullName);

        return new ProfileDto(
            userId, username, email, first, last, fullName,
            null, null, null, role,
            nameof(StaticConstants.Localization.English),
            IsEmailNotificationEnabled: true,
            IsPushNotificationEnabled: true,
            TwoFactorEnabled: false,
            IsEmailConfirmed: false);
    }

    /// <summary>
    /// Splits a stored full name into given and family parts.
    /// <para>
    /// The local record keeps one <c>FullName</c> while Keycloak keeps two fields, so the
    /// split happens on the way out and the join on the way in. Everything after the first
    /// space is treated as the family name, which keeps multi-word surnames intact.
    /// </para>
    /// </summary>
    private static (string? First, string? Last) SplitName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return (null, null);

        var trimmed = fullName.Trim();
        var space   = trimmed.IndexOf(' ');

        return space < 0
            ? (trimmed, null)
            : (trimmed[..space], trimmed[(space + 1)..].Trim());
    }
}
