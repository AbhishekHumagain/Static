using Microsoft.EntityFrameworkCore;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Backoffice.Moderation;

/// <summary>
/// The four content tables seen through one shape, so listing, filtering and paging are
/// written once instead of four times.
/// </summary>
internal sealed class ModerationSources(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<SrsDocument> srsRepo,
    IGenericRepository<WbsDocument> wbsRepo,
    IGenericRepository<User> userRepo)
{
    /// <summary>
    /// A row of any feature. A class with settable members rather than a record: EF can
    /// only translate filters and ordering applied after a projection when the
    /// projection is a member initialiser.
    /// </summary>
    internal sealed class Row
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public Guid? OwnerId { get; init; }
        public bool IsPublished { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
    }

    /// <summary>Every row of one feature. Soft-deleted rows are already filtered out.</summary>
    public IQueryable<Row> Query(ModerationFeature feature) => feature switch
    {
        // Lessons have no owner column; whoever created the row is the author.
        ModerationFeature.Playground => lessonRepo.GetAllNoTracking().Select(l => new Row
        {
            Id = l.Id, Title = l.Title, Description = l.Description, OwnerId = l.CreatorUserId,
            IsPublished = l.IsPublished, CreatedAt = l.CreationTime,
            UpdatedAt = l.LastModificationTime ?? l.CreationTime
        }),
        ModerationFeature.Uml => umlRepo.GetAllNoTracking().Select(d => new Row
        {
            Id = d.Id, Title = d.Title, Description = d.Description, OwnerId = d.OwnerId,
            IsPublished = d.IsPublished, CreatedAt = d.CreationTime,
            UpdatedAt = d.LastModificationTime ?? d.CreationTime
        }),
        ModerationFeature.Srs => srsRepo.GetAllNoTracking().Select(d => new Row
        {
            Id = d.Id, Title = d.Title, Description = d.Description, OwnerId = d.OwnerId,
            IsPublished = d.IsPublished, CreatedAt = d.CreationTime,
            UpdatedAt = d.LastModificationTime ?? d.CreationTime
        }),
        ModerationFeature.Wbs => wbsRepo.GetAllNoTracking().Select(d => new Row
        {
            Id = d.Id, Title = d.Title, Description = d.Description, OwnerId = d.OwnerId,
            IsPublished = d.IsPublished, CreatedAt = d.CreationTime,
            UpdatedAt = d.LastModificationTime ?? d.CreationTime
        }),
        _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null)
    };

    /// <summary>Narrows a feature's rows to those written by users holding <paramref name="role"/>.</summary>
    public IQueryable<Row> WrittenBy(IQueryable<Row> rows, StaticRole role)
    {
        var authors = userRepo.GetAllNoTracking()
            .Where(u => u.Role == role)
            .Select(u => (Guid?)u.Id);

        return rows.Where(r => authors.Contains(r.OwnerId));
    }

    /// <summary>Attaches each row's author and shapes it for the API.</summary>
    public async Task<List<ModeratedContentDto>> ToDtosAsync(
        IReadOnlyCollection<(ModerationFeature Feature, Row Row)> rows, CancellationToken ct)
    {
        var ownerIds = rows
            .Where(r => r.Row.OwnerId is not null)
            .Select(r => r.Row.OwnerId!.Value)
            .Distinct()
            .ToList();

        var owners = ownerIds.Count == 0
            ? []
            : await userRepo.GetAllNoTracking()
                .Where(u => ownerIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.Role })
                .ToDictionaryAsync(u => u.Id, ct);

        return rows.Select(r =>
        {
            var owner = r.Row.OwnerId is { } id && owners.TryGetValue(id, out var found) ? found : null;

            return new ModeratedContentDto(
                r.Row.Id,
                r.Feature,
                r.Row.Title,
                string.IsNullOrWhiteSpace(r.Row.Description) ? null : r.Row.Description,
                r.Row.OwnerId,
                owner?.FullName,
                owner?.Role.ToString(),
                r.Row.IsPublished,
                // Same rule the publish command enforces.
                r.Feature == ModerationFeature.Playground
                    || owner?.Role is StaticRole.Teacher or StaticRole.SuperAdmin,
                r.Row.CreatedAt,
                r.Row.UpdatedAt);
        }).ToList();
    }
}
