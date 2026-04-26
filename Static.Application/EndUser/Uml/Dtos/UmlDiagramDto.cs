namespace Static.Application.EndUser.Uml.Dtos;

/// <summary>Full diagram detail returned by get-by-id and create/update responses.</summary>
public sealed record UmlDiagramDto(
    Guid      Id,
    string    Title,
    string    Description,
    string    Content,
    string    DiagramType,
    Guid      OwnerId,
    bool      IsPublished,
    bool      IsTeacherContent,
    DateTime  CreationTime,
    DateTime? LastModificationTime);
