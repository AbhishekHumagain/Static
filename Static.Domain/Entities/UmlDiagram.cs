using Static.Domain.Common;

namespace Static.Domain.Entities;

/// <summary>
/// A saved PlantUML diagram belonging to a user.
/// </summary>
public class UmlDiagram : BaseAuditableEntity
{
    /// <summary>Display name for the diagram.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional description / notes.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Raw PlantUML source text (e.g. "@startuml ... @enduml").</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Diagram type tag chosen by the user (sequence, class, usecase, …).</summary>
    public string DiagramType { get; set; } = "sequence";

    /// <summary>Internal user ID (maps to Keycloak sub claim) of the owning user.</summary>
    public Guid OwnerId { get; set; }
}
