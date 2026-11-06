using Static.Domain.Enums;

namespace Static.Application.EndUser.Playground.Dtos;

public sealed record LessonSummaryDto(
    Guid Id,
    string Title,
    string Description,
    LessonCategory Category,
    string CategoryName,
    int OrderIndex,
    int ExampleCount,
    string? GroupName,
    string Difficulty,
    int EstimatedMinutes,
    bool IsPublished);
