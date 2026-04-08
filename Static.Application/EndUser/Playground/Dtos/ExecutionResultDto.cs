namespace Static.Application.EndUser.Playground.Dtos;

public sealed record ExecutionResultDto(
    bool Success,
    string Output,
    string? Error,
    int ExitCode,
    string Language,
    string Version);
