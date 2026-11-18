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

        // Fetch enough from each source to satisfy the requested page once merged. Capped:
        // this is a feed of what happened lately, and without a limit page=100000 would
        // read every table whole.
        var window = Math.Min(page * size, MaxWindow);

        // One after another, not Task.WhenAll: the repositories share a single scoped
        // DbContext, which allows only one operation at a time. Running them together
        // failed intermittently and left the feed empty.
        List<ActivityItemDto>[] streams =
        [
            await ContentStreamAsync("Playground", lessonRepo.GetAllNoTracking().Select(l => new ContentRow
            {
                Title = l.Title, CreationTime = l.CreationTime, CreatorUserId = l.CreatorUserId,
                LastModificationTime = l.LastModificationTime, LastModifierUserId = l.LastModifierUserId
            }), window, cancellationToken),
            await ContentStreamAsync("Uml", umlRepo.GetAllNoTracking().Select(d => new ContentRow
            {
                Title = d.Title, CreationTime = d.CreationTime, CreatorUserId = d.CreatorUserId,
                LastModificationTime = d.LastModificationTime, LastModifierUserId = d.LastModifierUserId
            }), window, cancellationToken),
            await ContentStreamAsync("Srs", srsRepo.GetAllNoTracking().Select(d => new ContentRow
            {
                Title = d.Title, CreationTime = d.CreationTime, CreatorUserId = d.CreatorUserId,
                LastModificationTime = d.LastModificationTime, LastModifierUserId = d.LastModifierUserId
            }), window, cancellationToken),
            await ContentStreamAsync("Wbs", wbsRepo.GetAllNoTracking().Select(d => new ContentRow
            {
                Title = d.Title, CreationTime = d.CreationTime, CreatorUserId = d.CreatorUserId,
                LastModificationTime = d.LastModificationTime, LastModifierUserId = d.LastModifierUserId
            }), window, cancellationToken),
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

    /// <summary>Most rows any one source contributes, however deep the page.</summary>
    private const int MaxWindow = 500;

    /// <summary>
    /// The five columns the feed shows. Each source is projected to this in SQL, so a
    /// lesson's or a diagram's whole content is never loaded to display its title.
    /// </summary>
    private sealed class ContentRow
    {
        public string Title { get; init; } = string.Empty;
        public DateTime CreationTime { get; init; }
        public Guid? CreatorUserId { get; init; }
        public DateTime? LastModificationTime { get; init; }
        public Guid? LastModifierUserId { get; init; }
    }

    private static async Task<List<ActivityItemDto>> ContentStreamAsync(
        string feature, IQueryable<ContentRow> source, int take, CancellationToken ct)
    {
        var rows = await source
            .OrderByDescending(e => e.LastModificationTime ?? e.CreationTime)
            .Take(take)
            .ToListAsync(ct);

        return rows
            .Select(e => new ActivityItemDto(
                feature,
                e.LastModificationTime.HasValue ? "Updated" : "Created",
                e.Title,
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
