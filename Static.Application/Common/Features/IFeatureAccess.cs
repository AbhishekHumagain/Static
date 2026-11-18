using Static.Domain.Enums;

namespace Static.Application.Common.Features;

/// <summary>Answers whether a platform feature is switched on.</summary>
public interface IFeatureAccess
{
    /// <summary>Every feature's setting, including those nobody has changed.</summary>
    Task<IReadOnlyList<FeatureFlagState>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Whether the signed-in user may use <paramref name="feature"/>. Always true for an
    /// administrator.
    /// </summary>
    Task<bool> IsEnabledForCurrentUserAsync(PlatformFeature feature, CancellationToken ct = default);

    /// <summary>Drops the cached settings; call after changing one.</summary>
    void Invalidate();
}
