using System.Text.Json;

namespace Static.Application.EndUser.Playground.Dtos;

/// <summary>
/// A "Try It" challenge. <see cref="SolutionCode"/> is only populated for teachers;
/// students fetch it separately via the solution endpoint.
/// </summary>
public sealed record ChallengeDto(
    Guid Id,
    Guid LessonId,
    string Title,
    string Instructions,
    string Difficulty,
    string Language,
    string StarterCode,
    string? SolutionCode,
    JsonElement Hints,
    JsonElement TestCases,
    int OrderIndex);

public sealed record ChallengeSolutionDto(Guid ChallengeId, string SolutionCode);

public sealed record TestCaseResultDto(
    string Name,
    bool Passed,
    string ExpectedOutput,
    string ActualOutput,
    string? Error);

public sealed record ChallengeRunResultDto(
    bool AllPassed,
    int Passed,
    int Total,
    List<TestCaseResultDto> Results);
