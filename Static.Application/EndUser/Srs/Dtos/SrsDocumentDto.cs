using Static.Domain.Enums;

namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsDocumentDto(
    Guid                Id,
    string              Title,
    string              Description,
    SrsMethodology      Methodology,
    string              MethodologyName,
    SrsDocumentStatus   Status,
    string              StatusName,
    string              Version,
    Guid                OwnerId,
    Guid?               TemplateId,
    bool                IsPublished,
    bool                IsTeacherContent,
    List<SrsSectionDto> Sections,
    DateTime            CreationTime,
    DateTime?           LastModificationTime);
