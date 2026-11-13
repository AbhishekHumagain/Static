using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Search;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.EndUser.Search;

/// <summary>
/// Global search across everything the signed-in user can open.
/// </summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/search")]
public sealed class SearchController : ApiControllerBase
{
    private const string TeacherRole    = "Teacher";
    private const string SuperAdminRole = "SuperAdmin";

    /// <summary>
    /// Search lessons, SRS documents, UML diagrams and WBS plans (and, for a SuperAdmin, users).
    /// Results respect the caller's role: students never see draft lessons, and nobody sees
    /// another user's unpublished documents. A term shorter than two characters returns no hits.
    /// Accessible by: any signed-in user.
    /// </summary>
    /// <param name="q">The search term. Case-insensitive; matched anywhere in the text.</param>
    /// <param name="limit">Most hits to return per kind. Capped at 20.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] int limit = GlobalSearchQuery.DefaultLimit,
        CancellationToken ct = default)
    {
        // A Keycloak token carries several role claims, so ask the principal rather than
        // reading "the" role.
        var isAdmin = User.IsInRole(SuperAdminRole);
        var isStaff = isAdmin || User.IsInRole(TeacherRole);

        var result = await Mediator.Send(
            new GlobalSearchQuery(q, limit, IncludeDrafts: isStaff, IncludeUsers: isAdmin), ct);

        return result.Match<IActionResult>(
            results => Ok(results),
            error   => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}
