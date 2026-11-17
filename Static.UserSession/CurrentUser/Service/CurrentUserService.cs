using Microsoft.AspNetCore.Http;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace Static.UserSession.CurrentUser.Service;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public bool IsUserAuthenticated => httpContextAccessor.HttpContext.User?.Identity?.IsAuthenticated ?? false;
    protected virtual string IdClaimType => ClaimTypes.NameIdentifier;
    protected virtual string NameClaimType => ClaimTypes.Name;
    protected virtual string EmailClaimType => ClaimTypes.Email;
    protected virtual string RoleClaimType => ClaimTypes.Role;
    public string UserId => TryGetClaimValue(IdClaimType, out var name) ? name : Constants.Unknown;
    public string UserRole => TryGetClaimValue(RoleClaimType, out var name) ? name : Constants.Unknown;
    public string UserName => TryGetClaimValue(NameClaimType, out var name) ? name : Constants.Unknown;
    public string UserEmail => TryGetClaimValue(EmailClaimType, out var email) ? email : Constants.Unknown;
    public HttpContext HttpContext => httpContextAccessor.HttpContext;
    public string? GetRequestHeader(string key) => HttpContext.Request.Headers[key];
    public string GetClaimValue(string claimType) => TryGetClaimValue(claimType, out var value) ? value : Constants.Unknown;
    public bool TryGetClaimValue(string claimType, [NotNullWhen(true)] [NotNullIfNotNull(nameof(defaultValue))] out string? claimValue, string? defaultValue = null)
    {
        if (httpContextAccessor.HttpContext?.User.Identity is ClaimsIdentity claimsIdentity)
        {
            var claim = claimsIdentity.FindFirst(claimType);
            if (claim != null)
            {
                claimValue = claim.Value;
                return true;
            }
        }

        claimValue = defaultValue;
        return false;
    }
}

public abstract class CurrentUserService<TUserId>(IHttpContextAccessor httpContextAccessor) : CurrentUserService(httpContextAccessor), ICurrentUserService<TUserId>
    where TUserId : struct
{
    public new abstract TUserId UserId { get; }

    public abstract TUserId? UserIdOrNull { get; }
}

public abstract class CurrentUserService<TUserId, TRoleEnum>(IHttpContextAccessor httpContextAccessor) : CurrentUserService<TUserId>(httpContextAccessor), ICurrentUserService<TUserId, TRoleEnum>
    where TUserId : struct
    where TRoleEnum : struct, Enum
{
    protected virtual TRoleEnum Default => (TRoleEnum)(object)-1;
    public new TRoleEnum UserRole => TryGetUserRole(out var userRole) ? userRole.Value : Default;
    public TRoleEnum? UserRoleOrNull => TryGetUserRole(out var userRole) ? userRole : null;

    /// <summary>
    /// Every role claim that names a <typeparamref name="TRoleEnum"/> value, in token order.
    /// An identity provider adds roles of its own to the same claim type (Keycloak:
    /// "default-roles-&lt;realm&gt;", "offline_access", "uma_authorization"), and they can
    /// come first — so the application role has to be looked for among all of them
    /// rather than read from the first claim.
    /// </summary>
    protected IReadOnlyList<TRoleEnum> UserRoles
    {
        get
        {
            if (HttpContext?.User.Identity is not ClaimsIdentity identity)
                return [];

            var roles = new List<TRoleEnum>();
            foreach (var claim in identity.FindAll(RoleClaimType))
            {
                // Names only: Enum.TryParse would also accept "0" and turn it into a role.
                if (claim.Value.Length == 0 || char.IsDigit(claim.Value[0]) || claim.Value[0] == '-')
                    continue;

                if (Enum.TryParse<TRoleEnum>(claim.Value, true, out var role)
                    && Enum.IsDefined(role)
                    && !roles.Contains(role))
                    roles.Add(role);
            }

            return roles;
        }
    }

    /// <summary>Which role represents a user who holds several. Token order by default.</summary>
    protected virtual TRoleEnum PickPrimaryRole(IReadOnlyList<TRoleEnum> roles) => roles[0];

    private bool TryGetUserRole([NotNullWhen(true)] out TRoleEnum? userRole)
    {
        var roles = UserRoles;
        if (roles.Count > 0)
        {
            userRole = PickPrimaryRole(roles);
            return true;
        }

        userRole = null;
        return false;
    }

    public bool IsUserRole(TRoleEnum role) => UserRoles.Contains(role);

    public bool IsUserRoleAnyOf(out TRoleEnum userRole, params TRoleEnum[] roles)
    {
        foreach (var held in UserRoles)
        {
            if (roles.Contains(held))
            {
                userRole = held;
                return true;
            }
        }

        userRole = UserRole;
        return false;
    }
}