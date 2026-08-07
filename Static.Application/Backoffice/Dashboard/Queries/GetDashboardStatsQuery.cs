using Static.Application.Backoffice.Dashboard.Dtos;
using Static.MediatR.Query;

namespace Static.Application.Backoffice.Dashboard.Queries;

/// <summary>
/// Returns aggregate user, content and login statistics for the admin dashboard.
/// Admin (SuperAdmin) use only.
/// </summary>
public sealed record GetDashboardStatsQuery : IQuery<DashboardStatsDto>;
