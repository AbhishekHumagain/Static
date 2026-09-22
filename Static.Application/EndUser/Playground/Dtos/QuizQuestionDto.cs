using System.Text.Json;

namespace Static.Application.EndUser.Playground.Dtos;

/// <summary>
/// A quiz question. <see cref="CorrectOptionIndex"/> and <see cref="Explanation"/> are only
/// populated for teachers; students get them back after answering.
/// </summary>
public sealed record QuizQuestionDto(
    Guid Id,
    Guid LessonId,
    string Question,
    string? CodeSnippet,
    JsonElement Options,
    int? CorrectOptionIndex,
    string? Explanation,
    int OrderIndex);

public sealed record QuizAnswerResultDto(
    Guid QuestionId,
    bool IsCorrect,
    int CorrectOptionIndex,
    string Explanation);
