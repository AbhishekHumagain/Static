using System.ComponentModel.DataAnnotations;
using Static.Domain.Common;
using Static.Domain.Enums;

namespace Static.Domain.Entities;

/// <summary>
/// An administrator's invitation for one person to create a Teacher account.
/// <para>
/// Teachers cannot self-register; a redeemable invitation is the only route to a
/// Teacher role. The raw token is never stored — only its SHA-256 hash — so a
/// database leak cannot be replayed into teacher accounts. The raw token exists
/// solely in the invitation link handed to the invitee.
/// </para>
/// </summary>
public class TeacherInvitation : BaseAuditableEntity
{
    public const int EmailLength     = 256;
    public const int NameLength      = 100;
    /// <summary>SHA-256 rendered as lowercase hex.</summary>
    public const int TokenHashLength = 64;
    public const int NoteLength      = 500;

    /// <summary>Who the invitation was issued to. Becomes the account's email.</summary>
    [StringLength(EmailLength)]
    public string Email { get; set; } = string.Empty;

    [StringLength(NameLength)]
    public string? FirstName { get; set; }

    [StringLength(NameLength)]
    public string? LastName { get; set; }

    /// <summary>SHA-256 of the raw token. Lookups hash the incoming token and compare.</summary>
    [StringLength(TokenHashLength)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public TeacherInvitationStatus Status { get; set; } = TeacherInvitationStatus.Pending;

    public DateTime? AcceptedAt { get; set; }

    /// <summary>Keycloak user id of the account created from this invitation.</summary>
    public Guid? AcceptedUserId { get; set; }

    /// <summary>When the invitation email last went out — null when it was never sent.</summary>
    public DateTime? LastSentAt { get; set; }

    /// <summary>How many times it has been sent, so resends are visible to admins.</summary>
    public int SendCount { get; set; }

    /// <summary>Optional note from the inviting admin, shown in the admin list.</summary>
    [StringLength(NoteLength)]
    public string? Note { get; set; }

    /// <summary>
    /// Whether this invitation can still be redeemed. Expiry is evaluated against
    /// <paramref name="now"/> rather than stored, so a lapsed invitation is refused
    /// even if nothing has swept it.
    /// </summary>
    public bool IsRedeemable(DateTime now) =>
        Status == TeacherInvitationStatus.Pending && ExpiresAt > now;
}
