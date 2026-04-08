using Static.Domain.Enums;

namespace Static.Application.EndUser.Playground.Dtos;

public sealed record LessonDetailDto(
    Guid Id,
    string Title,
    string Description,
    LessonCategory Category,
    string CategoryName,
    int OrderIndex,
    List<CodeExampleDto> CodeExamples);
