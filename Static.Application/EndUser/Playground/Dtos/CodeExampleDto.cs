using System.Text.Json;

namespace Static.Application.EndUser.Playground.Dtos;

public sealed record CodeExampleDto(
    Guid Id,
    Guid LessonId,
    string Title,
    string Description,
    string Code,
    string Language,
    string? ExpectedOutput,
    int OrderIndex,
    bool IsEditable,
    JsonElement WalkthroughSteps);
