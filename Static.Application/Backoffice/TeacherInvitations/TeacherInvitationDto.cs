using Static.Domain.Entities;
using Static.Domain.Enums;

namespace Static.Application.Backoffice.TeacherInvitations;

/// <summary>An invitation as shown to administrators.</summary>
public sealed record TeacherInvitationDto(
    Guid Id,
    string Email,
    string? FirstName,
    string? LastName,
    string Status,
    DateTime ExpiresAt,
    bool IsExpired,
    DateTime? AcceptedAt,
    DateTime? LastSentAt,
    int SendCount,
    string? Note,
    DateTime CreationTime,
    Guid? InvitedByUserId)
{
    public static TeacherInvitationDto From(TeacherInvitation invitation, DateTime now) =>
        new(invitation.Id,
            invitation.Email,
            invitation.FirstName,
            invitation.LastName,
            invitation.Status.ToString(),
            invitation.ExpiresAt,
            // Expiry is derived, so a lapsed invitation reads as expired in the UI without
            // anything having to sweep the table.
            invitation.Status == TeacherInvitationStatus.Pending && invitation.ExpiresAt <= now,
            invitation.AcceptedAt,
            invitation.LastSentAt,
            invitation.SendCount,
            invitation.Note,
            invitation.CreationTime,
            invitation.CreatorUserId);
}

/// <summary>
/// Result of issuing or resending an invitation.
/// <para>
/// <paramref name="AcceptUrl"/> is returned to the inviting administrator so the
/// invitation still works when email is not configured or delivery fails — they can copy
/// the link and send it themselves. It is only ever returned to the admin who just
/// created it, never from the list endpoint.
/// </para>
/// </summary>
public sealed record TeacherInvitationIssuedDto(
    TeacherInvitationDto Invitation,
    string AcceptUrl,
    bool EmailSent,
    string? DeliveryDetail);

/// <summary>
/// What an invitee is shown before redeeming a token.
/// <para>
/// Deliberately minimal: enough to confirm they opened the right link, with nothing
/// about who invited them or any other account.
/// </para>
/// </summary>
public sealed record InvitationPreviewDto(
    string Email,
    string? FirstName,
    string? LastName,
    DateTime ExpiresAt);
