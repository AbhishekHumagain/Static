using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Common.CurrentUserService;

public class CurrentUserService(
    IGenericRepository<User> userRepository,
    IHttpContextAccessor httpContextAccessor
) : UserSession.CurrentUser.Guid.CurrentUserService<StaticRole>(httpContextAccessor), ICurrentUserService
{
    // Same order the local user row is given when a token carries several app roles.
    private static readonly StaticRole[] RolePriority =
    [
        StaticRole.SuperAdmin, StaticRole.Teacher, StaticRole.Student
    ];

    protected override StaticRole PickPrimaryRole(IReadOnlyList<StaticRole> roles) =>
        RolePriority.FirstOrDefault(role => roles.Contains(role), roles[0]);

    public bool IsStaff => IsUserRoleAnyOf(out _, StaticRole.Teacher, StaticRole.SuperAdmin);
}

public static class CurrentUserServiceExtensions
{
    public static IServiceCollection AddCurrentUserService(this IServiceCollection services) =>
        services.AddScoped<ICurrentUserService, CurrentUserService>();
}