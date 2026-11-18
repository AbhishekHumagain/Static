using Static.Helper.Constants.EnumCollections;
using Static.Domain.Enums;
using Static.Application.Common.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Identity.Services;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Search;

/// <summary>
/// Searches everything the signed-in user is allowed to open: lessons, SRS documents,
/// UML diagrams and WBS plans, plus user accounts for a SuperAdmin.
/// <para>
/// Each kind applies the same visibility rule as its own list endpoint, so search can
/// never surface something the user could not otherwise reach: students get published
/// lessons only, and SDLC documents are the user's own or ones a teacher has published.
/// </para>
/// </summary>
/// <param name="Term">What to look for.</param>
/// <param name="Limit">Most hits to return per kind.</param>
/// <remarks>
/// Teachers and administrators also find unpublished lessons, and an administrator finds
/// user accounts. Both are decided in the handler from who is asking; they are not
/// parameters, so no caller can ask for more than its role allows.
/// </remarks>
public sealed record GlobalSearchQuery(
    string? Term,
    int Limit = GlobalSearchQuery.DefaultLimit)
    : IQuery<SearchResultsDto>
{
    public const int DefaultLimit = 5;
    public const int MaxLimit = 20;

    /// <summary>Shorter terms match nearly everything, so they return nothing instead.</summary>
    public const int MinTermLength = 2;
    public const int MaxTermLength = 100;
}

internal sealed class GlobalSearchQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<SrsDocument> srsRepo,
    IGenericRepository<UmlDiagram> umlRepo,
    IGenericRepository<WbsDocument> wbsRepo,
    IKeycloakAdminService keycloakAdmin,
    IFeatureAccess features,
    ILogger<GlobalSearchQueryHandler> logger)
    : IQueryHandler<GlobalSearchQuery, SearchResultsDto>
{
    private const int DetailLength = 140;

    public async Task<Result<SearchResultsDto>> Handle(
        GlobalSearchQuery request, CancellationToken cancellationToken)
    {
        var term = (request.Term ?? string.Empty).Trim().ToLowerInvariant();
        if (term.Length > GlobalSearchQuery.MaxTermLength)
            term = term[..GlobalSearchQuery.MaxTermLength];

        if (term.Length < GlobalSearchQuery.MinTermLength)
            return Result<SearchResultsDto>.From(new SearchResultsDto(string.Empty, []));

        var limit  = Math.Clamp(request.Limit, 1, GlobalSearchQuery.MaxLimit);
        var userId = currentUser.UserId;

        var includeDrafts = currentUser.IsStaff;
        var includeUsers  = currentUser.IsUserRole(StaticRole.SuperAdmin);

        // One query at a time: the repositories share a single scoped DbContext.
        var hits = new List<SearchHitDto>();
        // A feature that is switched off for this user is not searched: every hit would
        // lead to a page that refuses them.
        if (await features.IsEnabledForCurrentUserAsync(PlatformFeature.Playground, cancellationToken))
            hits.AddRange(await SearchLessonsAsync(term, limit, includeDrafts, cancellationToken));
        if (await features.IsEnabledForCurrentUserAsync(PlatformFeature.Srs, cancellationToken))
            hits.AddRange(await SearchSrsAsync(term, limit, userId, cancellationToken));
        if (await features.IsEnabledForCurrentUserAsync(PlatformFeature.Uml, cancellationToken))
            hits.AddRange(await SearchUmlAsync(term, limit, userId, cancellationToken));
        if (await features.IsEnabledForCurrentUserAsync(PlatformFeature.Wbs, cancellationToken))
            hits.AddRange(await SearchWbsAsync(term, limit, userId, cancellationToken));
        if (includeUsers)
            hits.AddRange(await SearchUsersAsync(term, limit, cancellationToken));

        return Result<SearchResultsDto>.From(new SearchResultsDto(term, hits));
    }

    /// <summary>
    /// A lesson matches on its title, description or menu group, or on the title of one of
    /// its sections or code examples. Staff also find drafts.
    /// </summary>
    private async Task<List<SearchHitDto>> SearchLessonsAsync(
        string term, int limit, bool includeDrafts, CancellationToken ct)
    {
        var rows = await lessonRepo.GetAllNoTracking()
            .Where(l => includeDrafts || l.IsPublished)
            .Where(l => l.Title.ToLower().Contains(term)
                     || l.Description.ToLower().Contains(term)
                     || (l.GroupName != null && l.GroupName.ToLower().Contains(term))
                     || l.ContentBlocks.Any(b => b.Title != null && b.Title.ToLower().Contains(term))
                     || l.CodeExamples.Any(e => e.Title.ToLower().Contains(term)))
            .OrderBy(l => l.Title.ToLower().StartsWith(term) ? 0 : l.Title.ToLower().Contains(term) ? 1 : 2)
            .ThenBy(l => l.Category)
            .ThenBy(l => l.OrderIndex)
            .Take(limit)
            .Select(l => new
            {
                l.Id,
                l.Title,
                l.Description,
                l.Category,
                l.IsPublished,
                TitleMatches = l.Title.ToLower().Contains(term),
                Section = l.ContentBlocks
                    .Where(b => b.Title != null && b.Title.ToLower().Contains(term))
                    .OrderBy(b => b.OrderIndex)
                    .Select(b => b.Title)
                    .FirstOrDefault(),
                Example = l.CodeExamples
                    .Where(e => e.Title.ToLower().Contains(term))
                    .OrderBy(e => e.OrderIndex)
                    .Select(e => e.Title)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return rows.Select(l => new SearchHitDto(
            SearchHitKind.Lesson,
            l.Id,
            l.Title,
            // When the title is not what matched, say what did.
            l.TitleMatches ? Shorten(l.Description)
                : l.Section is not null ? $"Section: {l.Section}"
                : l.Example is not null ? $"Code example: {l.Example}"
                : Shorten(l.Description),
            l.Category,
            l.IsPublished)).ToList();
    }

    private async Task<List<SearchHitDto>> SearchSrsAsync(string term, int limit, Guid userId, CancellationToken ct)
    {
        var rows = await srsRepo.GetAllNoTracking()
            .Where(d => d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent))
            .Where(d => d.Title.ToLower().Contains(term) || d.Description.ToLower().Contains(term))
            .OrderBy(d => d.Title.ToLower().StartsWith(term) ? 0 : d.Title.ToLower().Contains(term) ? 1 : 2)
            .ThenBy(d => d.Title)
            .Take(limit)
            .Select(d => new { d.Id, d.Title, d.Description, d.IsPublished })
            .ToListAsync(ct);

        return rows.Select(d => new SearchHitDto(
            SearchHitKind.SrsDocument, d.Id, d.Title, Shorten(d.Description), null, d.IsPublished)).ToList();
    }

    private async Task<List<SearchHitDto>> SearchUmlAsync(string term, int limit, Guid userId, CancellationToken ct)
    {
        var rows = await umlRepo.GetAllNoTracking()
            .Where(d => d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent))
            .Where(d => d.Title.ToLower().Contains(term) || d.Description.ToLower().Contains(term))
            .OrderBy(d => d.Title.ToLower().StartsWith(term) ? 0 : d.Title.ToLower().Contains(term) ? 1 : 2)
            .ThenBy(d => d.Title)
            .Take(limit)
            .Select(d => new { d.Id, d.Title, d.Description, d.IsPublished })
            .ToListAsync(ct);

        return rows.Select(d => new SearchHitDto(
            SearchHitKind.UmlDiagram, d.Id, d.Title, Shorten(d.Description), null, d.IsPublished)).ToList();
    }

    private async Task<List<SearchHitDto>> SearchWbsAsync(string term, int limit, Guid userId, CancellationToken ct)
    {
        var rows = await wbsRepo.GetAllNoTracking()
            .Where(d => d.OwnerId == userId || (d.IsPublished && d.IsTeacherContent))
            .Where(d => d.Title.ToLower().Contains(term) || d.Description.ToLower().Contains(term))
            .OrderBy(d => d.Title.ToLower().StartsWith(term) ? 0 : d.Title.ToLower().Contains(term) ? 1 : 2)
            .ThenBy(d => d.Title)
            .Take(limit)
            .Select(d => new { d.Id, d.Title, d.Description, d.IsPublished })
            .ToListAsync(ct);

        return rows.Select(d => new SearchHitDto(
            SearchHitKind.WbsDocument, d.Id, d.Title, Shorten(d.Description), null, d.IsPublished)).ToList();
    }

    /// <summary>
    /// SuperAdmin only — the controller decides that from the token. Asks Keycloak, the same source the User
    /// Management page lists from; the local user table only holds accounts that have saved a profile.
    /// </summary>
    private async Task<List<SearchHitDto>> SearchUsersAsync(string term, int limit, CancellationToken ct)
    {
        IReadOnlyList<KeycloakUserSummary> users;
        try
        {
            users = await keycloakAdmin.SearchUsersAsync(term, limit, ct);
        }
        catch (HttpRequestException ex)
        {
            // Keycloak being unreachable should cost the admin the Users group, not the whole search.
            logger.LogWarning(ex, "User search skipped: Keycloak did not answer");
            return [];
        }

        return users.Select(u =>
        {
            var name = $"{u.FirstName} {u.LastName}".Trim();
            return new SearchHitDto(
                SearchHitKind.User,
                u.Id,
                name.Length > 0 ? name : u.Username,
                string.Join(" · ", new[] { u.Username, u.Email }.Where(s => !string.IsNullOrWhiteSpace(s))),
                null,
                true);
        }).ToList();
    }

    private static string? Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        return text.Length <= DetailLength ? text : text[..DetailLength].TrimEnd() + "…";
    }
}
