using System.Net;
using Static.Results;

namespace Static.Application.Backoffice.TeacherInvitations;

/// <summary>Domain errors for the teacher-invitation lifecycle.</summary>
internal static class TeacherInvitationErrors
{
    public static Error NotFound(Guid id) =>
        new(HttpStatusCode.NotFound, $"Invitation '{id}' was not found.");

    public static Error AccountExists(string email) =>
        new(HttpStatusCode.Conflict,
            $"An account already exists for {email}. Invite a different address, " +
            "or change that user's role instead.");

    public static Error AlreadyInvited(string email) =>
        new(HttpStatusCode.Conflict,
            $"{email} already has a pending invitation. Resend or revoke it instead of issuing a second one.");

    public static Error NotPending(string status) =>
        new(HttpStatusCode.Conflict,
            $"This invitation is {status.ToLowerInvariant()} and can no longer be changed.");

    public static readonly Error IdentityProviderUnavailable =
        new(HttpStatusCode.BadGateway,
            "The identity provider is unavailable, so the invitation could not be checked. Please try again.");

    // ── Redemption (anonymous callers — deliberately vague) ──────────────────

    /// <summary>
    /// Returned for an unknown, expired, revoked or already-used token alike.
    /// <para>
    /// The caller is unauthenticated, so the response must not reveal whether a token
    /// exists or what became of it — that would let someone probe for live invitations.
    /// </para>
    /// </summary>
    public static readonly Error InvalidToken =
        new(HttpStatusCode.NotFound,
            "This invitation link is not valid. It may have expired or already been used. " +
            "Ask your administrator for a new one.");

    public static Error UsernameTaken(string username) =>
        new(HttpStatusCode.Conflict, $"The username '{username}' is taken. Please choose another.");
}
