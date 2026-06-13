using Static.Application.Backoffice.Dashboard.Dtos;
using Static.MediatR.Query;

namespace Static.Application.Backoffice.Dashboard.Queries;

/// <summary>
/// Returns a unified, time-ordered feed of recent activity (content created or
/// updated across every feature, plus login attempts) for the admin dashboard.
/// Admin (SuperAdmin) use only.
/// </summary>
/// <param name="Page">1-based page number.</param>
/// <param name="Size">Page size (max 100).</param>
public sealed record GetRecentActivitiesQuery(int Page = 1, int Size = 20)
    : IQuery<IReadOnlyList<ActivityItemDto>>;
