using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.API.Filter;
using Static.Application.Backoffice.Features;
using Static.Domain.Enums;
using Static.Helper.Constants.EnumCollections;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Backoffice.Features;

/// <summary>
/// Feature flags: switch Programming Concepts, UML, SRS and WBS on or off for students and
/// for teachers. Restricted to SuperAdmin only.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api-bo/features")]
public sealed class FeatureFlagsController : ApiBoControllerBase
{
    /// <summary>
    /// Every feature with its setting per role.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpGet]
    [PermissionRole("manage:features", StaticRole.SuperAdmin)]
    [ProducesResponseType(typeof(IReadOnlyList<FeatureFlagDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetFeatureFlagsQuery(), ct);

        return result.Match<IActionResult>(
            flags => Ok(flags),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Sets whether a feature is available to students and to teachers. Takes effect on
    /// their next request. Administrators always keep access.
    /// Accessible by: SuperAdmin.
    /// </summary>
    /// <param name="feature">Playground, Uml, Srs or Wbs.</param>
    /// <param name="request">The new setting for each role.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpPut("{feature}")]
    [PermissionRole("manage:features", StaticRole.SuperAdmin)]
    [ProducesResponseType(typeof(FeatureFlagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Set(
        PlatformFeature feature, [FromBody] SetFeatureFlagRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(
            new SetFeatureFlagCommand(feature, request.StudentEnabled, request.TeacherEnabled), ct);

        return result.Match<IActionResult>(
            () => Ok(new FeatureFlagDto(feature, request.StudentEnabled, request.TeacherEnabled)),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}

/// <summary>Payload for changing a feature flag.</summary>
/// <param name="StudentEnabled">Whether students may use the feature.</param>
/// <param name="TeacherEnabled">Whether teachers may use the feature.</param>
public sealed record SetFeatureFlagRequest(bool StudentEnabled, bool TeacherEnabled);
