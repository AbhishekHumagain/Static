using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Static.Application.Common.Features;
using Static.Domain.Enums;

namespace Static.API.Filter;

/// <summary>
/// Refuses the request with 403 when an administrator has switched the feature off for the
/// caller's role.
/// <para>
/// An action filter rather than an authorization filter so that it runs after
/// authentication and the role checks: an anonymous caller still gets 401, and the role
/// the decision depends on has been established by then.
/// </para>
/// Usage: <c>[RequiresFeature(PlatformFeature.Uml)]</c> on a controller or an action.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiresFeatureAttribute(PlatformFeature feature) : Attribute, IAsyncActionFilter
{
    /// <summary>The feature the controller or action belongs to.</summary>
    public PlatformFeature Feature { get; } = feature;

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var features = context.HttpContext.RequestServices.GetRequiredService<IFeatureAccess>();

        if (await features.IsEnabledForCurrentUserAsync(Feature, context.HttpContext.RequestAborted))
        {
            await next();
            return;
        }

        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title  = "Feature unavailable",
            Detail = "This feature has been turned off by an administrator."
        })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
    }
}
