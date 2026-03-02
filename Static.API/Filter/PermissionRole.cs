using Static.Helper.Constants.EnumCollections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace Static.API.Filter;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class PermissionRoleAttribute(string permission, params StaticRole[] roles) : AuthorizeAttribute, IAsyncAuthorizationFilter
{
    public StaticRole[] Roles { get; set; } = roles;
    
    public string Permission  { get; set; } = permission;
    
    public PermissionRoleAttribute() : this(string.Empty,[])
    {
    }
    
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.Any(em => em is AllowAnonymousAttribute))
        {
            return;
        }
        
        await CheckRole(context);

    }
    
    private async Task CheckRole(AuthorizationFilterContext context)
    {
        
        var user = context.HttpContext.User;
        
        if (user.Identity is not { IsAuthenticated: true })
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        
        if (Roles.Length <=0)
        {
            return;
        }
        
        var userRoleString = user.Claims
                           .FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

        if (string.IsNullOrWhiteSpace(userRoleString))
        {
            context.Result = new ForbidResult();
            return;
        }

        var checkRole = Enum.TryParse<StaticRole>(userRoleString, true, out var role);
        if (!checkRole)
        {
            context.Result = new ForbidResult();
            return;
        }
            
        if (role == StaticRole.SuperAdmin)
        {
            return;
        }

        if (!Roles.Contains(role))
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        
        // // Check if the user has the required permissions
        // //Todo: Get From Redis only then FallBack to gRPc Client  
        // var hasRoles = false;
        // var identityClient = context.HttpContext.RequestServices
        //                             .GetRequiredService<IStaticIdentityClientService>();
        //
        // hasRoles = await identityClient.CheckRoleAsync(new() { Role = userRoleString });
        //
        // if (!hasRoles)
        // {
        //     context.Result = new UnauthorizedResult();
        //     return;
        // }
        //
        // var checkPermissionDto = new CheckRolePermissionRequest { Role = userRoleString };
        // checkPermissionDto.Permissions.Add(Permission);
        // var checkPermission = await identityClient.CheckRolePermissionAsync(checkPermissionDto);
        //
        // if (!checkPermission)
        // {
        //     context.Result = new UnauthorizedResult();
        //     return;
        // };
        context.Result = new UnauthorizedResult();
        return;
    }
}