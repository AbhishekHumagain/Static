using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>
/// Full template detail including the complete nested node tree.
/// Used to preview a template before creating a document from it.
/// </summary>
public sealed record WbsTemplateDto(
    Guid                   Id,
    string                 Name,
    string                 Description,
    WbsMethodology         Methodology,
    string                 MethodologyName,
    List<WbsTemplateNodeDto> Nodes);
