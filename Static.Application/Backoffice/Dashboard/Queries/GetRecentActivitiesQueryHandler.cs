using Microsoft.EntityFrameworkCore;
using Static.Application.Backoffice.Dashboard.Dtos;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Dashboard.Queries;

/// <summary>
/// Pulls the most recent rows from each content feature and the login-attempt
/// log, normalises them into <see cref="ActivityItemDto"/>, then merges and
/// sorts the streams in memory to produce a single paginated feed.
/// </summary>
internal sealed class GetRecentActivitiesQueryHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<SrsDocument> srsRepo,
    IGenericRepository<WbsDocument> wbsRepo,
    IGenericRepository<UserLoginAttempt> loginRepo)
    : IQueryHandler<GetRecentActivitiesQuery, IReadOnlyList<ActivityItemDto>>
{
    public async Task<Result<IReadOnlyList<ActivityItemDto>>> Handle(
        GetRecentActivitiesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.Size, 1, 100);

        // Fetch enough from each source to satisfy the requested page once merged.
        var window = page * size;

        // One after another, not Task.WhenAll: the repositories share a single scoped
        // DbContext, which allows only one operation at a time. Running them together
        // failed intermittently and left the feed empty.
        List<ActivityItemDto>[] streams =
        [
            await ContentStreamAsync(lessonRepo, "Playground", l => l.Title, window, cancellationToken),
            await ContentStreamAsync(umlRepo, "Uml", d => d.Title, window, cancellationToken),
            await ContentStreamAsync(srsRepo, "Srs", d => d.Title, window, cancellationToken),
            await ContentStreamAsync(wbsRepo, "Wbs", d => d.Title, window, cancellationToken),
            await LoginStreamAsync(window, cancellationToken),
        ];

        var merged = streams
            .SelectMany(s => s)
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * size)
            .Take(size)
            .ToList();

        return Result<IReadOnlyList<ActivityItemDto>>.From(merged);
    }

    private static async Task<List<ActivityItemDto>> ContentStreamAsync<T>(
        IGenericRepository<T> repo,
        string feature,
        System.Linq.Expressions.Expression<Func<T, string>> titleSelector,
        int take,
        CancellationToken ct)
        where T : Domain.Common.BaseAuditableEntity
    {
        var titleFunc = titleSelector.Compile();

        var rows = await repo.GetAllNoTracking()
            .OrderByDescending(e => e.LastModificationTime ?? e.CreationTime)
            .Take(take)
            .ToListAsync(ct);

        return rows
            .Select(e => new ActivityItemDto(
                feature,
                e.LastModificationTime.HasValue ? "Updated" : "Created",
                titleFunc(e),
                e.LastModifierUserId ?? e.CreatorUserId,
                e.LastModificationTime ?? e.CreationTime))
            .ToList();
    }

    private async Task<List<ActivityItemDto>> LoginStreamAsync(int take, CancellationToken ct)
    {
        var rows = await loginRepo.GetAllNoTracking()
            .OrderByDescending(a => a.CreationTime)
            .Take(take)
            .Select(a => new
            {
                a.UserId,
                a.UserNameOrEmailAddress,
                a.Result,
                a.CreationTime
            })
            .ToListAsync(ct);

        return rows
            .Select(a => new ActivityItemDto(
                "Auth",
                "Login",
                $"{a.UserNameOrEmailAddress} ({a.Result})",
                a.UserId,
                a.CreationTime))
            .ToList();
    }
}
