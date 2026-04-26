using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>
/// Full document detail including the complete nested node tree.
/// The <see cref="Nodes"/> list contains only root-level nodes;
/// each node's <see cref="WbsNodeDto.Children"/> recursively hold descendants.
/// </summary>
public sealed record WbsDocumentDto(
    Guid              Id,
    string            Title,
    string            Description,
    WbsMethodology    Methodology,
    string            MethodologyName,
    WbsDocumentStatus Status,
    string            StatusName,
    string            Version,
    Guid              OwnerId,
    Guid?             TemplateId,
    bool              IsPublished,
    bool              IsTeacherContent,
    List<WbsNodeDto>  Nodes,
    DateTime          CreationTime,
    DateTime?         LastModificationTime);
