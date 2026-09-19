using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Playground;

internal static class PlaygroundErrors
{
    public static readonly Error LessonNotFound =
        new(HttpStatusCode.NotFound, "Lesson not found.");

    public static readonly Error CodeExampleNotFound =
        new(HttpStatusCode.NotFound, "Code example not found.");

    public static readonly Error ContentBlockNotFound =
        new(HttpStatusCode.NotFound, "Content block not found.");

    public static readonly Error ChallengeNotFound =
        new(HttpStatusCode.NotFound, "Challenge not found.");

    public static readonly Error QuizQuestionNotFound =
        new(HttpStatusCode.NotFound, "Quiz question not found.");

    public static readonly Error InvalidQuizOption =
        new(HttpStatusCode.BadRequest, "Selected option is out of range.");

    public static readonly Error ExecutionFailed =
        new(HttpStatusCode.BadGateway, "Code execution service is unavailable. Please try again.");

    public static readonly Error CodeTooLong =
        new(HttpStatusCode.BadRequest, "Code exceeds the maximum allowed length of 10,000 characters.");

    public static readonly Error UnsupportedLanguage =
        new(HttpStatusCode.BadRequest, "Only Python is supported at this time.");
}
