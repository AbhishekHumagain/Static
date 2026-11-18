using Static.API.Configurations;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Profile.Commands;
using Static.Application.EndUser.Profile.Queries;
using Static.Domain.Entities;
using Static.Helper.Constants;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.EndUser.Profile;

/// <summary>
/// The signed-in user's own profile.
/// <para>
/// Every endpoint acts on the caller's own record, taken from the access token — no
/// endpoint here accepts a user id, so one user can never read or edit another's profile.
/// Administrative user management lives under <c>/api-bo/users</c>.
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/profile")]
public sealed class ProfileController : ApiControllerBase
{
    /// <summary>Get your own profile.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetMyProfileQuery(), ct);

        return result.Match<IActionResult>(
            profile => Ok(profile),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Update your name, nickname and phone number. The name is mirrored to the identity
    /// provider so it survives your next sign-in.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> UpdateMine(
        [FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateMyProfileCommand(
                request.FirstName,
                request.LastName,
                request.NickName,
                request.PhoneNumber), ct);

        return result.Match<IActionResult>(
            profile => Ok(profile),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Update your language and notification preferences.</summary>
    [HttpPut("preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] UpdatePreferencesRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new UpdateMyPreferencesCommand(
                request.Localization,
                request.IsEmailNotificationEnabled,
                request.IsPushNotificationEnabled), ct);

        return result.Match<IActionResult>(
            profile => Ok(profile),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Upload a new avatar. PNG, JPEG or WebP, up to 512 KB.
    /// <para>
    /// The image is stored in the database and served back from
    /// <c>GET /api/profile/photo/{userId}</c>. There is no object storage in this
    /// deployment, and a file written inside the container would not survive a redeploy.
    /// </para>
    /// </summary>
    [HttpPost("photo")]
    [RequestSizeLimit(UserAvatar.MaxContentBytes + 8 * 1024)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return Problem(detail: "No image was received.", statusCode: StatusCodes.Status400BadRequest);

        // Read here so the handler takes plain bytes and stays independent of HTTP.
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);

        var result = await Mediator.Send(
            new UploadMyPhotoCommand(buffer.ToArray(), file.ContentType ?? string.Empty), ct);

        return result.Match<IActionResult>(
            profile => Ok(profile),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>Remove your avatar.</summary>
    [HttpDelete("photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemovePhoto(CancellationToken ct)
    {
        var result = await Mediator.Send(new RemoveMyPhotoCommand(), ct);

        return result.Match<IActionResult>(
            profile => Ok(profile),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Serve a user's avatar.
    /// <para>
    /// Anonymous, because an <c>&lt;img&gt;</c> tag cannot send a bearer token. The id is
    /// the unguessable Keycloak subject and the response is only the picture, so this
    /// exposes nothing an authenticated page would not already show.
    /// </para>
    /// </summary>
    [AllowAnonymous]
    [HttpGet("photo/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPhoto(Guid userId, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetUserAvatarQuery(userId), ct);

        return result.Match<IActionResult>(
            avatar =>
            {
                // Safe to cache hard: the stored URL carries a version query string that
                // changes whenever the image does.
                Response.Headers.CacheControl = "private, max-age=86400";
                return File(avatar.Content, avatar.ContentType);
            },
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Change your password. Your current password is required — holding a valid session
    /// is not sufficient.
    /// </summary>
    [EnableRateLimiting(RateLimitPolicies.Password)]
    [HttpPost("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new ChangeMyPasswordCommand(request.CurrentPassword, request.NewPassword), ct);

        return result.Match<IActionResult>(
            NoContent,
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>Editable profile details.</summary>
public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? NickName,
    string? PhoneNumber);

/// <summary>Language and notification preferences.</summary>
public sealed record UpdatePreferencesRequest(
    StaticConstants.Localization Localization,
    bool IsEmailNotificationEnabled,
    bool IsPushNotificationEnabled);

/// <summary>Current and replacement password.</summary>
public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
