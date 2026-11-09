namespace Static.Domain.Enums;

/// <summary>
/// Lifecycle of a teacher invitation.
/// <para>
/// Numeric values are persisted — never renumber them. "Expired" is deliberately
/// absent: expiry is derived from <c>ExpiresAt</c> so an invitation cannot be left
/// in a stale state by a missed background job.
/// </para>
/// </summary>
public enum TeacherInvitationStatus
{
    /// <summary>Issued and still redeemable, provided it has not passed its expiry.</summary>
    Pending = 1,

    /// <summary>Redeemed — the teacher account exists. Terminal.</summary>
    Accepted = 2,

    /// <summary>Withdrawn by an administrator before being redeemed. Terminal.</summary>
    Revoked = 3
}
