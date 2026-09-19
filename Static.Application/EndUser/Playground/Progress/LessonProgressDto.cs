namespace Static.Application.EndUser.Playground.Progress;

/// <summary>The signed-in user's progress through one lesson.</summary>
public sealed record LessonProgressDto(
    Guid LessonId,
    List<string> VisitedSteps,
    List<QuizAnswerStateDto> QuizAnswers,
    List<Guid> ChallengesPassed,
    bool QuizDone,
    bool IsComplete);

/// <summary>A saved quiz answer, graded against the question as it is now.</summary>
public sealed record QuizAnswerStateDto(
    Guid QuestionId,
    int Selected,
    bool IsCorrect,
    int CorrectOptionIndex,
    string Explanation);
