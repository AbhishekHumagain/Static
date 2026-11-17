using System.Net;
using Static.Results;

namespace Static.Application.Backoffice.Moderation;

internal static class ModerationErrors
{
    public static readonly Error ContentNotFound =
        new(HttpStatusCode.NotFound, "That content no longer exists.");

    public static readonly Error StudentContent =
        new(HttpStatusCode.Conflict, "Only content written by a teacher or an administrator can be published.");

    public static readonly Error ReasonTooLong =
        new(HttpStatusCode.BadRequest, $"The reason can be at most {MaxReasonLength} characters.");

    public const int MaxReasonLength = 500;
}
