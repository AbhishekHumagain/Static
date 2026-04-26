using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>
/// A single WBS node as returned by the API.
/// <see cref="Children"/> contains the node's direct descendants, forming a
/// nested tree that the FE can render as a draw.io-style canvas or outline.
/// </summary>
public sealed record WbsNodeDto(
    Guid            Id,
    Guid            DocumentId,
    Guid?           ParentNodeId,
    string          Title,
    string          Description,
    WbsNodeType     NodeType,
    string          NodeTypeName,
    WbsNodeStatus   Status,
    string          StatusName,
    int             OrderIndex,
    int             Level,
    string          WbsCode,
    string?         Color,
    int?            DurationDays,
    string?         AssignedTo,
    double?         PositionX,
    double?         PositionY,
    DateTime        CreationTime,
    DateTime?       LastModificationTime,
    List<WbsNodeDto> Children);
