using Microsoft.EntityFrameworkCore;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Moderation.Queries;

/// <summary>
/// Lists content from every feature for an administrator to review, newest change first.
/// </summary>
/// <param name="Feature">Limit to one feature; null for all.</param>
/// <param name="Search">Matches titles, case-insensitively.</param>
/// <param name="IsPublished">Limit to published or unpublished content; null for both.</param>
/// <param name="AuthorRole">Limit to content written by users with this role; null for anyone.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="Size">Page size (max 100).</param>
public sealed record GetModerationContentQuery(
    ModerationFeature? Feature = null,
    string? Search = null,
    bool? IsPublished = null,
    StaticRole? AuthorRole = null,
    int Page = 1,
    int Size = 20) : IQuery<ModerationPageDto>;

internal sealed class GetModerationContentQueryHandler(ModerationSources sources)
    : IQueryHandler<GetModerationContentQuery, ModerationPageDto>
{
    public async Task<Result<ModerationPageDto>> Handle(
        GetModerationContentQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.Size, 1, 100);
        var term = request.Search?.Trim().ToLower();

        IQueryable<ModerationSources.Row> Filtered(ModerationFeature feature)
        {
            var rows = sources.Query(feature);

            if (!string.IsNullOrEmpty(term))
                rows = rows.Where(r => r.Title.ToLower().Contains(term));

            if (request.IsPublished is { } published)
                rows = rows.Where(r => r.IsPublished == published);

            if (request.AuthorRole is { } role)
                rows = sources.WrittenBy(rows, role);

            return rows;
        }

        // Each feature is its own table, so the page is assembled from all of them:
        // take enough of each to fill the requested page, then merge and cut. The queries
        // run one after another because the repositories share a single DbContext, which
        // allows only one operation at a time.
        var window = page * size;
        var counts = new Dictionary<ModerationFeature, int>();
        var merged = new List<(ModerationFeature Feature, ModerationSources.Row Row)>();

        foreach (var feature in ModerationFeatureExtensions.All)
        {
            var rows = Filtered(feature);
            counts[feature] = await rows.CountAsync(cancellationToken);

            if (request.Feature is { } only && only != feature) continue;
            if (counts[feature] == 0) continue;

            var newest = await rows
                .OrderByDescending(r => r.UpdatedAt)
                .ThenBy(r => r.Id)
                .Take(window)
                .ToListAsync(cancellationToken);

            merged.AddRange(newest.Select(r => (feature, r)));
        }

        var pageRows = merged
            .OrderByDescending(r => r.Row.UpdatedAt)
            .ThenBy(r => r.Row.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToList();

        var total = request.Feature is { } selected ? counts[selected] : counts.Values.Sum();

        return Result<ModerationPageDto>.From(new ModerationPageDto(
            await sources.ToDtosAsync(pageRows, cancellationToken), total, page, size, counts));
    }
}
