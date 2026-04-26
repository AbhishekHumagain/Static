using Static.Domain.Enums;

namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsDocumentSummaryDto(
    Guid              Id,
    string            Title,
    string            Description,
    SrsMethodology    Methodology,
    string            MethodologyName,
    SrsDocumentStatus Status,
    string            StatusName,
    string            Version,
    Guid              OwnerId,
    int               SectionCount,
    bool              IsPublished,
    bool              IsTeacherContent,
    DateTime          CreationTime,
    DateTime?         LastModificationTime);
