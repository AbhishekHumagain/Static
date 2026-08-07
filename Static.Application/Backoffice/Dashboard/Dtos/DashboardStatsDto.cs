namespace Static.Application.Backoffice.Dashboard.Dtos;

/// <summary>
/// Top-level snapshot powering the admin dashboard: user, content and login
/// statistics aggregated across every end-user feature.
/// </summary>
public sealed record DashboardStatsDto(
    UserStatsDto Users,
    IReadOnlyList<ContentStatDto> Content,
    ContentStatDto ContentTotals,
    LoginStatsDto Logins);
