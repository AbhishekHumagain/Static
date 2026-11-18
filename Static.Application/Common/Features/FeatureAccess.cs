using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Common.Features;

/// <summary>
/// The settings, held in memory between requests. The feature check runs on every request
/// to a gated controller, so reading the table each time would add a query to all of them.
/// <para>
/// A singleton, because the cache has to outlive the request. It is a snapshot swapped
/// whole rather than a dictionary edited in place, so readers never see a half-updated set.
/// </para>
/// </summary>
internal sealed class FeatureFlagCache
{
    /// <summary>
    /// How long a snapshot is trusted. A change made here is applied at once through
    /// <see cref="Clear"/>; the lifetime only bounds how long another API instance, or a
    /// row edited directly in the database, can go unnoticed.
    /// </summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    private sealed record Snapshot(IReadOnlyList<FeatureFlagState> Flags, DateTime LoadedAt);

    private volatile Snapshot? _snapshot;

    public IReadOnlyList<FeatureFlagState>? Get()
    {
        var snapshot = _snapshot;
        return snapshot is not null && DateTime.UtcNow - snapshot.LoadedAt < Lifetime ? snapshot.Flags : null;
    }

    public void Set(IReadOnlyList<FeatureFlagState> flags) => _snapshot = new Snapshot(flags, DateTime.UtcNow);

    public void Clear() => _snapshot = null;
}

internal sealed class FeatureAccess(
    FeatureFlagCache cache,
    IGenericRepository<FeatureFlag> flagRepo,
    ICurrentUserService currentUser) : IFeatureAccess
{
    public async Task<IReadOnlyList<FeatureFlagState>> GetAllAsync(CancellationToken ct = default)
    {
        if (cache.Get() is { } cached)
            return cached;

        var stored = await flagRepo.GetAllNoTracking()
            .Select(f => new FeatureFlagState(f.Feature, f.StudentEnabled, f.TeacherEnabled))
            .ToListAsync(ct);

        // One entry per feature, in a fixed order, whether or not it has a row.
        var flags = Enum.GetValues<PlatformFeature>()
            .Select(feature => stored.FirstOrDefault(f => f.Feature == feature) ?? FeatureFlagState.Default(feature))
            .ToList();

        cache.Set(flags);
        return flags;
    }

    public async Task<bool> IsEnabledForCurrentUserAsync(PlatformFeature feature, CancellationToken ct = default)
    {
        // Administrators are never locked out; see FeatureFlag.
        if (currentUser.IsUserRole(StaticRole.SuperAdmin))
            return true;

        var flag = (await GetAllAsync(ct)).First(f => f.Feature == feature);

        return currentUser.IsUserRole(StaticRole.Teacher) ? flag.TeacherEnabled : flag.StudentEnabled;
    }

    public void Invalidate() => cache.Clear();
}
