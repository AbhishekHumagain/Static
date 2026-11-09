using Static.Application.Common.CurrentUserService;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Profile.Commands;

/// <summary>
/// Replaces the signed-in user's avatar with an uploaded image.
/// <para>
/// Takes raw bytes rather than an <c>IFormFile</c> so the rules below can be exercised
/// without an HTTP request. The image is stored in the database and served back through
/// <c>GET /api/profile/photo/{userId}</c>; <see cref="User.PhotoUrl"/> holds that path.
/// </para>
/// </summary>
public sealed record UploadMyPhotoCommand(
    byte[] Content,
    string ContentType) : ICommand<ProfileDto>;

internal sealed class UploadMyPhotoCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo,
    IGenericRepository<UserAvatar> avatarRepo,
    IDateTimeProvider clock) : ICommandHandler<UploadMyPhotoCommand, ProfileDto>
{
    /// <summary>
    /// Raster formats only. SVG is excluded deliberately: it is a document that can carry
    /// script, and nothing about an avatar needs it.
    /// </summary>
    private static readonly string[] AllowedContentTypes =
    [
        "image/png", "image/jpeg", "image/webp"
    ];

    public async Task<Result<ProfileDto>> Handle(
        UploadMyPhotoCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        if (request.Content.Length == 0)
            return ProfileErrors.PhotoEmpty;

        if (request.Content.Length > UserAvatar.MaxContentBytes)
            return ProfileErrors.PhotoTooLarge(UserAvatar.MaxContentBytes);

        var contentType = request.ContentType.Split(';')[0].Trim().ToLowerInvariant();

        if (!AllowedContentTypes.Contains(contentType))
            return ProfileErrors.PhotoTypeNotAllowed;

        // The declared content type is caller-controlled, so the bytes are checked too.
        // Otherwise an HTML or SVG payload could be stored under image/png and later
        // served back with that type to a browser.
        if (!LooksLikeImage(request.Content, contentType))
            return ProfileErrors.PhotoNotAnImage;

        var existing = await avatarRepo.FirstOrDefaultAsync(
            a => a.Id == userId, cancellationToken: cancellationToken);

        if (existing is null)
        {
            await avatarRepo.InsertAsync(new UserAvatar
            {
                Id          = userId,
                Content     = request.Content,
                ContentType = contentType
            }, cancellationToken);
        }
        else
        {
            existing.Content     = request.Content;
            existing.ContentType = contentType;
            avatarRepo.Update(existing);
        }

        // The query string changes on every upload so browsers and caches fetch the new
        // image instead of the one they already hold for this URL.
        var photoUrl = $"/api/profile/photo/{userId}?v={clock.Now.Ticks}";

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == userId, cancellationToken: cancellationToken);

        if (user is null)
        {
            user = new User
            {
                Id           = userId,
                FullName     = currentUser.GetClaimValue("name"),
                EmailAddress = currentUser.UserEmail,
                // StaticRole.SuperAdmin is 0, so an absent role claim must not fall
                // through to it by default.
                Role         = currentUser.UserRoleOrNull ?? StaticRole.Student,
                PhotoUrl     = photoUrl
            };
            await userRepo.InsertAsync(user, cancellationToken);
        }
        else
        {
            user.PhotoUrl = photoUrl;
            userRepo.Update(user);
        }

        return Result<ProfileDto>.From(
            ProfileDto.From(user, currentUser.Username() ?? string.Empty));
    }

    /// <summary>
    /// Checks the file's magic bytes against the declared type.
    /// <para>
    /// A deliberately small check rather than a decode: it is enough to reject a
    /// mislabelled document, and decoding would mean taking on an imaging dependency.
    /// </para>
    /// </summary>
    private static bool LooksLikeImage(byte[] content, string contentType) => contentType switch
    {
        // \x89 P N G \r \n \x1a \n
        "image/png" => content.Length > 8 &&
                       content[0] == 0x89 && content[1] == 0x50 &&
                       content[2] == 0x4E && content[3] == 0x47,

        // SOI marker
        "image/jpeg" => content.Length > 3 &&
                        content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF,

        // "RIFF" .... "WEBP"
        "image/webp" => content.Length > 12 &&
                        content[0] == 0x52 && content[1] == 0x49 &&
                        content[2] == 0x46 && content[3] == 0x46 &&
                        content[8] == 0x57 && content[9] == 0x45 &&
                        content[10] == 0x42 && content[11] == 0x50,

        _ => false
    };
}
