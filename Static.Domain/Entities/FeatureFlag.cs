using Static.Domain.Common;
using Static.Domain.Enums;

namespace Static.Domain.Entities;

/// <summary>
/// Whether one platform feature is available to students and to teachers.
/// <para>
/// A feature with no row is on for everyone, so the table only ever holds features an
/// administrator has changed. There is no column for administrators: they always have
/// access, which is what stops one from switching a feature off and locking themselves out
/// of the screen that would switch it back on.
/// </para>
/// </summary>
public class FeatureFlag : BaseAuditableEntity
{
    public PlatformFeature Feature { get; set; }

    public bool StudentEnabled { get; set; } = true;

    public bool TeacherEnabled { get; set; } = true;
}
