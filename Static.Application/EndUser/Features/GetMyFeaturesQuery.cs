using Static.Application.Common.Features;
using Static.Domain.Enums;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Features;

/// <summary>Whether one feature is available to the person asking.</summary>
public sealed record MyFeatureDto(PlatformFeature Feature, bool Enabled);

/// <summary>
/// Which platform features the signed-in user may use, so the client can hide what is
/// switched off instead of offering pages that would be refused.
/// </summary>
public sealed record GetMyFeaturesQuery : IQuery<IReadOnlyList<MyFeatureDto>>;

internal sealed class GetMyFeaturesQueryHandler(IFeatureAccess features)
    : IQueryHandler<GetMyFeaturesQuery, IReadOnlyList<MyFeatureDto>>
{
    public async Task<Result<IReadOnlyList<MyFeatureDto>>> Handle(
        GetMyFeaturesQuery request, CancellationToken cancellationToken)
    {
        var mine = new List<MyFeatureDto>();

        foreach (var feature in Enum.GetValues<PlatformFeature>())
            mine.Add(new MyFeatureDto(
                feature, await features.IsEnabledForCurrentUserAsync(feature, cancellationToken)));

        return Result<IReadOnlyList<MyFeatureDto>>.From(mine);
    }
}
