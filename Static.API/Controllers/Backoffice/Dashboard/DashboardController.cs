using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.API.Filter;
using Static.Application.Backoffice.Dashboard.Queries;
using Static.Helper.Constants.EnumCollections;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.Backoffice.Dashboard;

/// <summary>
/// Admin dashboard: aggregate statistics and a cross-feature activity feed used
/// to monitor what students and teachers are doing across the platform.
/// Restricted to SuperAdmin only.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api-bo/dashboard")]
public sealed class DashboardController : ApiBoControllerBase
{
    /// <summary>
    /// Returns user, content and login statistics aggregated across every feature.
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpGet("stats")]
    [PermissionRole("read:dashboard", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetDashboardStatsQuery(), ct);

        return result.Match<IActionResult>(
            stats => Ok(stats),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }

    /// <summary>
    /// Returns a unified, time-ordered feed of recent student and teacher activity
    /// (content created/updated and login attempts).
    /// Accessible by: SuperAdmin.
    /// </summary>
    [HttpGet("activities")]
    [PermissionRole("read:dashboard", StaticRole.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivities(
        [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default)
    {
        var result = await Mediator.Send(new GetRecentActivitiesQuery(page, size), ct);

        // return Ok(result);
        return result.Match<IActionResult>(
            activities => Ok(new { data = activities, page, size, count = activities.Count }),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}
