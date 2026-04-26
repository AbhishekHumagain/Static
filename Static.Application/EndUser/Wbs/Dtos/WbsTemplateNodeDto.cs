using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>A single node in a WBS template's predefined hierarchy.</summary>
public sealed record WbsTemplateNodeDto(
    Guid                   Id,
    Guid                   TemplateId,
    Guid?                  ParentNodeId,
    string                 Title,
    string                 Description,
    WbsNodeType            NodeType,
    string                 NodeTypeName,
    string                 WbsCode,
    int                    OrderIndex,
    int                    Level,
    string?                Color,
    List<WbsTemplateNodeDto> Children);
