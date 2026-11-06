using Static.Domain.Enums;

namespace Static.Application.EndUser.Playground.Dtos;

public sealed record LessonDetailDto(
    Guid Id,
    string Title,
    string Description,
    LessonCategory Category,
    string CategoryName,
    int OrderIndex,
    string? GroupName,
    string Difficulty,
    int EstimatedMinutes,
    bool IsPublished,
    List<CodeExampleDto> CodeExamples,
    List<ContentBlockDto> ContentBlocks,
    List<ChallengeDto> Challenges,
    List<QuizQuestionDto> QuizQuestions);
