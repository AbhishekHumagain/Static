using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Notifications;

internal static class NotificationErrors
{
    public static readonly Error NotSignedIn =
        new(HttpStatusCode.Unauthorized, "You must be signed in to read your notifications.");

    /// <summary>
    /// Returned both for a notification that does not exist and for one belonging to
    /// somebody else, so the response cannot be used to discover other users' ids.
    /// </summary>
    public static readonly Error NotFound =
        new(HttpStatusCode.NotFound, "That notification was not found.");
}
