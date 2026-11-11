using Static.Domain.Common;
using Static.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Static.Domain.Entities;

/// <summary>
/// One notification delivered to one user.
/// <para>
/// The row is the record of record: it is written before any delivery is attempted, so an
/// unreachable browser or a failing mail server costs the user the push, not the
/// notification itself — it is simply waiting in their bell the next time they look.
/// </para>
/// </summary>
public class UserNotification : BaseAuditableEntity
{
    public const int TitleLength = 256;
    public const int LinkLength  = 500;

    [ForeignKey("User")] public Guid UserId { get; set; }
    public virtual User User { get; set; }

    public NotificationType Type { get; set; }

    [Required] [StringLength(TitleLength)] public string Title { get; set; }

    public string? Message { get; set; }

    /// <summary>Where clicking the notification takes the user, as an app-relative path.</summary>
    [StringLength(LinkLength)]
    public string? Link { get; set; }

    /// <summary>Extra structured context, as JSON. Not interpreted by the delivery pipeline.</summary>
    public string? Payload { get; set; }

    public bool IsSeen { get; set; }

    /// <summary>
    /// When the email copy was accepted by a mail server, or null if none was sent —
    /// because the user opted out, none was configured, or it failed. Recorded so a job
    /// retry cannot send the same email twice.
    /// </summary>
    public DateTime? EmailSentAt { get; set; }
}