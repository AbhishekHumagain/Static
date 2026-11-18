using Microsoft.EntityFrameworkCore;
using Static.Application.Backoffice.Dashboard.Dtos;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Dashboard.Queries;

/// <summary>
/// Builds the dashboard snapshot by aggregating the local user store, every
/// content feature (Playground, UML, SRS, WBS) and recent login attempts.
/// All counts honour the global soft-delete filter applied by the repository.
/// </summary>
internal sealed class GetDashboardStatsQueryHandler(
    IGenericRepository<User> userRepo,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<SrsDocument> srsRepo,
    IGenericRepository<WbsDocument> wbsRepo,
    IGenericRepository<UserLoginAttempt> loginRepo)
    : IQueryHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    public async Task<Result<DashboardStatsDto>> Handle(
        GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        var users = await BuildUserStatsAsync(cancellationToken);
        var content = await BuildContentStatsAsync(cancellationToken);
        var logins = await BuildLoginStatsAsync(cancellationToken);

        var totals = new ContentStatDto(
            "All",
            content.Sum(c => c.Total),
            content.Sum(c => c.Published),
            content.Sum(c => c.Unpublished),
            content.Sum(c => c.TeacherContent),
            content.Sum(c => c.StudentContent));

        return Result<DashboardStatsDto>.From(
            new DashboardStatsDto(users, content, totals, logins));
    }

    private async Task<UserStatsDto> BuildUserStatsAsync(CancellationToken ct)
    {
        var grouped = await userRepo.GetAllNoTracking()
            .GroupBy(u => u.Role)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var active = await userRepo.CountAsync(
            u => u.Status == StaticConstants.Status.Active, ct);
        var total = grouped.Sum(g => g.Count);

        var byRole = grouped
            .Select(g => new RoleCountDto(g.Role.ToString(), g.Count))
            .OrderByDescending(r => r.Count)
            .ToList();

        int CountFor(StaticRole role) =>
            grouped.Where(g => g.Role == role).Sum(g => g.Count);

        return new UserStatsDto(
            total,
            active,
            total - active,
            CountFor(StaticRole.Student),
            CountFor(StaticRole.Teacher),
            CountFor(StaticRole.SuperAdmin),
            byRole);
    }

    private async Task<IReadOnlyList<ContentStatDto>> BuildContentStatsAsync(CancellationToken ct)
    {
        // Playground lessons: published flag, but no per-role authoring split.
        var lessonTotal = await lessonRepo.CountAsync(ct);
        var lessonPublished = await lessonRepo.CountAsync(l => l.IsPublished, ct);

        // Lessons only. The total used to add code examples as well, which made it larger
        // than published + unpublished and disagree with every other row in the table.
        var playground = new ContentStatDto(
            "Playground",
            lessonTotal,
            lessonPublished,
            lessonTotal - lessonPublished,
            0,
            0);

        var uml = await BuildPublishableStatAsync(
            "Uml", umlRepo.GetAllNoTracking(), d => d.IsPublished, d => d.IsTeacherContent, ct);
        var srs = await BuildPublishableStatAsync(
            "Srs", srsRepo.GetAllNoTracking(), d => d.IsPublished, d => d.IsTeacherContent, ct);
        var wbs = await BuildPublishableStatAsync(
            "Wbs", wbsRepo.GetAllNoTracking(), d => d.IsPublished, d => d.IsTeacherContent, ct);

        return new[] { playground, uml, srs, wbs };
    }

    private static async Task<ContentStatDto> BuildPublishableStatAsync<T>(
        string feature,
        IQueryable<T> source,
        System.Linq.Expressions.Expression<Func<T, bool>> publishedSelector,
        System.Linq.Expressions.Expression<Func<T, bool>> teacherSelector,
        CancellationToken ct)
    {
        var total = await source.CountAsync(ct);
        var published = await source.CountAsync(publishedSelector, ct);
        var teacher = await source.CountAsync(teacherSelector, ct);

        return new ContentStatDto(
            feature,
            total,
            published,
            total - published,
            teacher,
            total - teacher);
    }

    private async Task<LoginStatsDto> BuildLoginStatsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var dayAgo = now.AddDays(-1);
        var weekAgo = now.AddDays(-7);

        var total = await loginRepo.CountAsync(ct);
        var successful = await loginRepo.CountAsync(a => a.Result == LoginResultType.Success, ct);
        var last24h = await loginRepo.CountAsync(a => a.CreationTime >= dayAgo, ct);
        var last7d = await loginRepo.CountAsync(a => a.CreationTime >= weekAgo, ct);

        return new LoginStatsDto(total, successful, total - successful, last24h, last7d);
    }
}
