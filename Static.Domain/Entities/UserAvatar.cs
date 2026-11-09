using System.ComponentModel.DataAnnotations;
using Static.Domain.Common;

namespace Static.Domain.Entities;

/// <summary>
/// A user's avatar image, stored in the database.
/// <para>
/// Kept here rather than in object storage because this deployment has no S3 bucket, and
/// an avatar is small, single per user, and must survive a container redeploy — which a
/// file written inside the container would not. Held in its own table rather than as
/// columns on <see cref="User"/> so that loading a profile does not drag the image bytes
/// along with it; they are read only when the image itself is served.
/// </para>
/// </summary>
public class UserAvatar : BaseAuditableEntity
{
    public const int ContentTypeLength = 100;

    /// <summary>Largest avatar accepted, in bytes. The client downscales before upload.</summary>
    public const int MaxContentBytes = 512 * 1024;

    /// <summary>
    /// The image bytes. <see cref="BaseAuditableEntity.Id"/> is the owning user's id, so
    /// this is a one-to-one with <see cref="User"/> and needs no separate key.
    /// </summary>
    public byte[] Content { get; set; } = [];

    /// <summary>Validated against an allow-list on upload and echoed when serving.</summary>
    [StringLength(ContentTypeLength)]
    public string ContentType { get; set; } = string.Empty;
}
