using Static.Domain.Enums;

namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsTemplateDto(
    Guid                        Id,
    string                      Name,
    string                      Description,
    SrsMethodology              Methodology,
    string                      MethodologyName,
    List<SrsTemplateSectionDto> Sections);
