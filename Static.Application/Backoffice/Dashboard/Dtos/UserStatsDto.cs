namespace Static.Application.Backoffice.Dashboard.Dtos;

/// <summary>
/// User population breakdown sourced from the local user store.
/// </summary>
public sealed record UserStatsDto(
    int Total,
    int Active,
    int Inactive,
    int Students,
    int Teachers,
    int Admins,
    IReadOnlyList<RoleCountDto> ByRole);

/// <summary>Number of users holding a given <see cref="Static.Helper.Constants.EnumCollections.StaticRole"/>.</summary>
public sealed record RoleCountDto(
    string Role,
    int Count);
