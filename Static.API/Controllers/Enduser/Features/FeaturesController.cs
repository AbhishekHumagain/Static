using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Static.API.Controllers.Helper;
using Static.Application.EndUser.Features;
using ServiceCollectionExtensions = Static.Identity.Extensions.ServiceCollectionExtensions;

namespace Static.API.Controllers.EndUser.Features;

/// <summary>Which platform features the signed-in user may use.</summary>
[Authorize(AuthenticationSchemes = ServiceCollectionExtensions.KeycloakScheme)]
[Route("api/features")]
public sealed class FeaturesController : ApiControllerBase
{
    /// <summary>
    /// Every platform feature with whether it is switched on for the caller's role.
    /// Administrators always see every feature as enabled.
    /// Accessible by: any signed-in user.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MyFeatureDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetMyFeaturesQuery(), ct);

        return result.Match<IActionResult>(
            features => Ok(features),
            error => Problem(detail: error.Message, statusCode: (int)error.Code));
    }
}
