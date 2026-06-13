namespace Static.Application.Backoffice.Dashboard.Dtos;

/// <summary>
/// A single entry in the admin activity feed — a content item that was created
/// or last modified, or a login attempt — normalised across every feature so
/// the dashboard can present a unified, time-ordered stream.
/// </summary>
public sealed record ActivityItemDto(
    /// <summary>Feature the activity belongs to (e.g. "Playground", "Uml", "Srs", "Wbs", "Auth").</summary>
    string Feature,
    /// <summary>What happened: "Created", "Updated" or "Login".</summary>
    string Action,
    /// <summary>Human-readable title/subject of the affected item.</summary>
    string Title,
    /// <summary>Id of the acting user (creator/modifier/login subject), when known.</summary>
    Guid? UserId,
    /// <summary>When the activity occurred (UTC).</summary>
    DateTime Timestamp);
