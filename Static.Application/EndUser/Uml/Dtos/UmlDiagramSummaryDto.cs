namespace Static.Application.EndUser.Uml.Dtos;

/// <summary>Lightweight list item — no full content, just metadata.</summary>
public sealed record UmlDiagramSummaryDto(
    Guid   Id,
    string Title,
    string Description,
    string DiagramType,
    DateTime CreationTime,
    DateTime? LastModificationTime);
