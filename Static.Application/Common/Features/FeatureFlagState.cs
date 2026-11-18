using Static.Domain.Enums;

namespace Static.Application.Common.Features;

/// <summary>One feature's availability per role.</summary>
public sealed record FeatureFlagState(PlatformFeature Feature, bool StudentEnabled, bool TeacherEnabled)
{
    /// <summary>What a feature is when nobody has changed it.</summary>
    public static FeatureFlagState Default(PlatformFeature feature) => new(feature, true, true);
}
