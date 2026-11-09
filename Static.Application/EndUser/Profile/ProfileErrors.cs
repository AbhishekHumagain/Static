using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Profile;

/// <summary>Domain errors for a user editing their own profile.</summary>
internal static class ProfileErrors
{
    public static readonly Error NotSignedIn =
        new(HttpStatusCode.Unauthorized, "You must be signed in to view your profile.");

    public static Error NickNameTaken(string nickName) =>
        new(HttpStatusCode.Conflict, $"The nickname '{nickName}' is already taken.");

    public static readonly Error CurrentPasswordWrong =
        new(HttpStatusCode.BadRequest, "Your current password is not correct.");

    public static readonly Error SamePassword =
        new(HttpStatusCode.BadRequest, "Your new password must be different from the current one.");

    // ── Avatar ───────────────────────────────────────────────────────────────

    public static readonly Error AvatarNotFound =
        new(HttpStatusCode.NotFound, "This user has no photo.");

    public static readonly Error PhotoEmpty =
        new(HttpStatusCode.BadRequest, "No image was received.");

    public static Error PhotoTooLarge(int maxBytes) =>
        new(HttpStatusCode.BadRequest,
            $"That image is too large. Please choose one under {maxBytes / 1024} KB.");

    public static readonly Error PhotoTypeNotAllowed =
        new(HttpStatusCode.BadRequest, "Photos must be a PNG, JPEG or WebP image.");

    public static readonly Error PhotoNotAnImage =
        new(HttpStatusCode.BadRequest,
            "That file is not a valid image, or its contents do not match its type.");

    public static readonly Error UsernameUnavailable =
        new(HttpStatusCode.BadGateway,
            "Your username could not be read from your session, so your password cannot be "
            + "verified. Please sign out and in again.");

    public static readonly Error IdentityProviderUnavailable =
        new(HttpStatusCode.BadGateway,
            "The identity provider is unavailable, so your changes were not saved. Please try again.");
}
