using Static.Domain.Enums;

namespace Static.Application.Backoffice.Playground.Analytics;

/// <summary>How students are getting on with the Programming Concepts lessons.</summary>
/// <param name="Learners">Students who have opened at least one lesson.</param>
/// <param name="LessonsStarted">Student–lesson pairs with any saved progress.</param>
/// <param name="LessonsCompleted">Of those, how many are complete.</param>
/// <param name="QuizAnswers">Saved answers to quiz questions that still exist.</param>
/// <param name="QuizCorrect">Of those, how many are correct.</param>
public sealed record PlaygroundAnalyticsDto(
    int Learners,
    int LessonsStarted,
    int LessonsCompleted,
    int QuizAnswers,
    int QuizCorrect,
    List<LessonAnalyticsDto> Lessons);

/// <summary>One lesson's share of the figures above. Lessons nobody has opened are listed with zeros.</summary>
public sealed record LessonAnalyticsDto(
    Guid LessonId,
    string Title,
    LessonCategory Category,
    bool IsPublished,
    int Started,
    int Completed,
    int QuizAnswers,
    int QuizCorrect);
