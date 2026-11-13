using Static.Domain.Enums;

namespace Static.Application.EndUser.Search;

/// <summary>What a search hit points at. Serialised by name.</summary>
public enum SearchHitKind
{
    Lesson,
    SrsDocument,
    UmlDiagram,
    WbsDocument,
    User
}

/// <summary>Results of one search, at most <c>limit</c> per kind, best match first within a kind.</summary>
/// <param name="Query">The term as it was searched: trimmed and lower-cased. Empty when it was too short.</param>
public sealed record SearchResultsDto(string Query, List<SearchHitDto> Hits);

/// <param name="Detail">A line of context: where the match was found, or the item's description.</param>
/// <param name="Category">The subject, for lessons only.</param>
/// <param name="IsPublished">False for a draft. Users are always reported as true.</param>
public sealed record SearchHitDto(
    SearchHitKind Kind,
    Guid Id,
    string Title,
    string? Detail,
    LessonCategory? Category,
    bool IsPublished);
