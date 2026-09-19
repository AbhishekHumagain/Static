using System.Text.Json;
using Static.Domain.Enums;

namespace Static.Application.EndUser.Playground.Dtos;

public sealed record ContentBlockDto(
    Guid Id,
    Guid LessonId,
    LessonStep Step,
    ContentBlockType BlockType,
    string? Title,
    JsonElement Data,
    int OrderIndex);
