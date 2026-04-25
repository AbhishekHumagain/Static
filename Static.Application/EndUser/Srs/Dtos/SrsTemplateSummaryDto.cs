using Static.Domain.Enums;

namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsTemplateSummaryDto(
    Guid           Id,
    string         Name,
    string         Description,
    SrsMethodology Methodology,
    string         MethodologyName,
    int            SectionCount);
