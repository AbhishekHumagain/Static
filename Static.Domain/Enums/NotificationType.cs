namespace Static.Domain.Enums;

/// <summary>
/// Kinds of notification Orion raises.
/// <para>
/// Replaces <c>StaticConstants.UserNotificationTypes</c> on <c>UserNotification.Type</c>,
/// which described the template project this repository was forked from
/// (PackagePurchased, SubjectExtend, TestPaper…) and never matched anything here. The
/// column is reused rather than added: the notification feature was never functional —
/// no broker and no job server ran — so no rows exist to reinterpret.
/// </para>
/// <para>
/// Numeric values are persisted; never renumber them.
/// </para>
/// </summary>
public enum NotificationType
{
    // ── Content ──────────────────────────────────────────────────────────────

    /// <summary>A teacher published a lesson. Sent to students.</summary>
    LessonPublished = 1,

    /// <summary>
    /// A teacher published a UML diagram, SRS document or WBS document. Sent to students.
    /// </summary>
    DocumentPublished = 2,

    // ── Progress ─────────────────────────────────────────────────────────────

    /// <summary>The recipient finished every step of a lesson.</summary>
    LessonCompleted = 10,

    /// <summary>The recipient answered a lesson's quiz correctly throughout.</summary>
    QuizPassed = 11,

    // ── Teacher invitations ──────────────────────────────────────────────────

    /// <summary>An invitation was redeemed. Sent to the administrator who issued it.</summary>
    InvitationAccepted = 20,

    // ── Account and security ─────────────────────────────────────────────────

    /// <summary>
    /// The recipient's password was changed. Delivered by email even when the user has
    /// turned email notifications off: it is how someone finds out about an account
    /// takeover, not a preference.
    /// </summary>
    PasswordChanged = 30,

    /// <summary>The recipient's profile details were changed.</summary>
    ProfileUpdated = 31,

    // ── Moderation ───────────────────────────────────────────────────────────

    /// <summary>
    /// An administrator unpublished or removed something the recipient created.
    /// </summary>
    ContentModerated = 40
}

/// <summary>Which notification types ignore the recipient's email preference.</summary>
public static class NotificationTypeExtensions
{
    /// <summary>
    /// Security notices are sent regardless of preferences. Letting a user mute the only
    /// signal that their account was tampered with would defeat the point of sending it.
    /// </summary>
    public static bool IsSecurityNotice(this NotificationType type) =>
        type is NotificationType.PasswordChanged;
}
