namespace Static.Application.Backoffice.Dashboard.Dtos;

/// <summary>
/// Per-feature content counts. <see cref="Feature"/> is the feature label
/// (e.g. "Playground", "Uml", "Srs", "Wbs"); the remaining fields break the
/// total down by lifecycle and authoring role where the feature supports it.
/// </summary>
public sealed record ContentStatDto(
    string Feature,
    int Total,
    int Published,
    int Unpublished,
    int TeacherContent,
    int StudentContent);
