using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.API.Filter;
using Static.Application.Backoffice.Moderation;
using Static.Application.Backoffice.Moderation.Commands;
using Static.Application.Backoffice.Moderation.Queries;
using Static.Helper.Constants.EnumCollections;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Backoffice.Moderation;

/// <summary>
/// Content moderation: review, unpublish or delete what teachers and students have
/// created in the Playground, UML, SRS and WBS features.
/// Restricted to SuperAdmin only.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api-bo/moderation")]
public sealed class ModerationController : ApiBoControllerBase
{
    /// <summary>
    /// Lists content across every feature, most recently changed first.
    /// Accessible by: SuperAdmin.
    /// </summary>
    /// <param name="feature">Playground, Uml, Srs or Wbs. Omit for all.</param>
    /// <param name="search">Matches titles.</param>
    /// <param name="isPublished">true or false to filter by status. Omit for both.</param>
    /// <param name="authorRole">Student, Teacher or SuperAdmin. Omit for anyone.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="size">Page size (max 100).</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("content")]
    [PermissionRole("moderate:content", StaticRole.SuperAdmin)]
    [ProducesResponseType(typeof(ModerationPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetContent(
        [FromQuery] ModerationFeature? feature = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isPublished = null,
        [FromQuery] StaticRole? authorRole = null,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await Mediator.Send(
            new GetModerationContentQuery(feature, search, isPublished, authorRole, page, size), ct);

        return result.Match<IActionResult>(
            content => Ok(content),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// One piece of content with a plain-text preview, including content that is
    /// unpublished or owned by someone else.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpGet("content/{feature}/{id:guid}")]
    [PermissionRole("moderate:content", StaticRole.SuperAdmin)]
    [ProducesResponseType(typeof(ModerationContentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContentDetail(
        ModerationFeature feature, Guid id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetModerationContentDetailQuery(feature, id), ct);

        return result.Match<IActionResult>(
            detail => Ok(detail),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Hides a piece of content from students without deleting it, and tells its author.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpPatch("content/{feature}/{id:guid}/unpublish")]
    [PermissionRole("moderate:content", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unpublish(
        ModerationFeature feature, Guid id, [FromBody] ModerationActionRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new UnpublishContentCommand(feature, id, request.Reason), ct);

        return result.Match<IActionResult>(
            () => Ok(new { id, feature, isPublished = false }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Makes a piece of content visible to students again, and tells its author. Only
    /// content written by a teacher or an administrator can be published; a student's
    /// document returns 409.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpPatch("content/{feature}/{id:guid}/publish")]
    [PermissionRole("moderate:content", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Publish(
        ModerationFeature feature, Guid id, [FromBody] ModerationActionRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new PublishContentCommand(feature, id, request.Reason), ct);

        return result.Match<IActionResult>(
            () => Ok(new { id, feature, isPublished = true }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Deletes a piece of content, whoever owns it, and tells its author.
    /// Accessible by: SuperAdmin.
    /// </summary>
    /// <param name="feature">Playground, Uml, Srs or Wbs.</param>
    /// <param name="id">The content's id.</param>
    /// <param name="reason">Optional note passed on to the author.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpDelete("content/{feature}/{id:guid}")]
    [PermissionRole("moderate:content", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        ModerationFeature feature, Guid id, [FromQuery] string? reason, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteContentCommand(feature, id, reason), ct);

        return result.Match<IActionResult>(
            () => NoContent(),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

/// <summary>Payload for a moderation action.</summary>
/// <param name="Reason">Optional note passed on to the content's author (max 500 characters).</param>
public sealed record ModerationActionRequest(string? Reason);
