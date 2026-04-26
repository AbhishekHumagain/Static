using Static.Domain.Enums;

namespace Static.Application.EndUser.Wbs.Dtos;

/// <summary>Lightweight document summary — no node content. Used in list views.</summary>
public sealed record WbsDocumentSummaryDto(
    Guid              Id,
    string            Title,
    string            Description,
    WbsMethodology    Methodology,
    string            MethodologyName,
    WbsDocumentStatus Status,
    string            StatusName,
    string            Version,
    int               NodeCount,
    Guid              OwnerId,
    Guid?             TemplateId,
    bool              IsPublished,
    bool              IsTeacherContent,
    DateTime          CreationTime,
    DateTime?         LastModificationTime);
