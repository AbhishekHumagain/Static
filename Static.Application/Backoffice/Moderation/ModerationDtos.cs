namespace Static.Application.Backoffice.Moderation;

/// <summary>One piece of content in the moderation list.</summary>
/// <param name="Detail">Short description, shown under the title.</param>
/// <param name="OwnerId">Who created it. Null for content that predates authorship tracking.</param>
/// <param name="OwnerName">The author's name, when they have a local user record.</param>
/// <param name="OwnerRole">Student, Teacher or SuperAdmin, when known.</param>
/// <param name="CanPublish">
/// False for a student's document: students' work is never shown to other students, so
/// there is nothing an administrator could publish.
/// </param>
public sealed record ModeratedContentDto(
    Guid Id,
    ModerationFeature Feature,
    string Title,
    string? Detail,
    Guid? OwnerId,
    string? OwnerName,
    string? OwnerRole,
    bool IsPublished,
    bool CanPublish,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>A page of the moderation list.</summary>
/// <param name="Total">Everything that matches the filters, across pages.</param>
/// <param name="Counts">
/// Matches per feature under the same search, status and author filters — whatever
/// feature is selected — so the feature tabs can show how much is behind each.
/// </param>
public sealed record ModerationPageDto(
    IReadOnlyList<ModeratedContentDto> Items,
    int Total,
    int Page,
    int Size,
    IReadOnlyDictionary<ModerationFeature, int> Counts);

/// <summary>One block of a content preview.</summary>
/// <param name="Level">Nesting depth, for outlines such as a WBS tree. Zero for flat content.</param>
/// <param name="IsCode">True when <paramref name="Text"/> is source code and should keep its whitespace.</param>
public sealed record ModerationPreviewSectionDto(string Heading, string Text, int Level, bool IsCode);

/// <summary>Everything an administrator needs to judge one piece of content.</summary>
public sealed record ModerationContentDetailDto(
    ModeratedContentDto Item,
    IReadOnlyList<ModerationPreviewSectionDto> Sections);
