using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>Lightweight template summary used in the "Select a template" picker.</summary>
public sealed record WbsTemplateSummaryDto(
    Guid           Id,
    string         Name,
    string         Description,
    WbsMethodology Methodology,
    string         MethodologyName,
    int            NodeCount);
