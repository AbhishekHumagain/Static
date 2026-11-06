using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Entities.Playground;

namespace Static.Application.EndUser.Playground;

internal static class PlaygroundMapper
{
    /// <summary>
    /// Maps a fully-loaded lesson to its detail DTO.
    /// When <paramref name="includeAnswers"/> is false (students), challenge solutions and
    /// quiz answers/explanations are stripped.
    /// </summary>
    public static LessonDetailDto ToDetailDto(Lesson lesson, bool includeAnswers) => new(
        lesson.Id,
        lesson.Title,
        lesson.Description,
        lesson.Category,
        lesson.Category.ToString(),
        lesson.OrderIndex,
        lesson.GroupName,
        lesson.Difficulty,
        lesson.EstimatedMinutes,
        lesson.IsPublished,
        lesson.CodeExamples
            .Where(e => !e.IsDeleted)
            .OrderBy(e => e.OrderIndex)
            .Select(ToDto)
            .ToList(),
        lesson.ContentBlocks
            .Where(b => !b.IsDeleted)
            .OrderBy(b => b.Step).ThenBy(b => b.OrderIndex)
            .Select(ToDto)
            .ToList(),
        lesson.Challenges
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.OrderIndex)
            .Select(c => ToDto(c, includeAnswers))
            .ToList(),
        lesson.QuizQuestions
            .Where(q => !q.IsDeleted)
            .OrderBy(q => q.OrderIndex)
            .Select(q => ToDto(q, includeAnswers))
            .ToList());

    public static CodeExampleDto ToDto(CodeExample e) => new(
        e.Id, e.LessonId, e.Title, e.Description, e.Code, e.Language,
        e.ExpectedOutput, e.OrderIndex, e.IsEditable,
        PlaygroundJson.Parse(e.WalkthroughSteps));

    public static ContentBlockDto ToDto(LessonContentBlock b) => new(
        b.Id, b.LessonId, b.Step, b.BlockType, b.Title,
        PlaygroundJson.Parse(b.Data, "{}"), b.OrderIndex);

    public static ChallengeDto ToDto(CodingChallenge c, bool includeAnswers) => new(
        c.Id, c.LessonId, c.Title, c.Instructions, c.Difficulty, c.Language, c.StarterCode,
        includeAnswers ? c.SolutionCode : null,
        PlaygroundJson.Parse(c.Hints),
        PlaygroundJson.Parse(c.TestCases),
        c.OrderIndex);

    public static QuizQuestionDto ToDto(QuizQuestion q, bool includeAnswers) => new(
        q.Id, q.LessonId, q.Question, q.CodeSnippet,
        PlaygroundJson.Parse(q.Options),
        includeAnswers ? q.CorrectOptionIndex : null,
        includeAnswers ? q.Explanation : null,
        q.OrderIndex);
}
