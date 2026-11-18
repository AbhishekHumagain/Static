using Microsoft.EntityFrameworkCore;
using Static.Application.Common.Features;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.Features;

/// <summary>One feature's setting, as the administration screen shows it.</summary>
public sealed record FeatureFlagDto(PlatformFeature Feature, bool StudentEnabled, bool TeacherEnabled);

/// <summary>Every feature with its per-role setting. Administrators only.</summary>
public sealed record GetFeatureFlagsQuery : IQuery<IReadOnlyList<FeatureFlagDto>>;

internal sealed class GetFeatureFlagsQueryHandler(IFeatureAccess features)
    : IQueryHandler<GetFeatureFlagsQuery, IReadOnlyList<FeatureFlagDto>>
{
    public async Task<Result<IReadOnlyList<FeatureFlagDto>>> Handle(
        GetFeatureFlagsQuery request, CancellationToken cancellationToken)
    {
        var flags = await features.GetAllAsync(cancellationToken);

        return Result<IReadOnlyList<FeatureFlagDto>>.From(
            flags.Select(f => new FeatureFlagDto(f.Feature, f.StudentEnabled, f.TeacherEnabled)).ToList());
    }
}

/// <summary>Switches a feature on or off for students and for teachers. Administrators only.</summary>
public sealed record SetFeatureFlagCommand(PlatformFeature Feature, bool StudentEnabled, bool TeacherEnabled)
    : ICommand;

internal sealed class SetFeatureFlagCommandHandler(
    IGenericRepository<FeatureFlag> flagRepo,
    IFeatureAccess features)
    : ICommandHandler<SetFeatureFlagCommand>
{
    public async Task<Result> Handle(SetFeatureFlagCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Feature))
            return new Error(System.Net.HttpStatusCode.BadRequest, "Unknown feature.");

        var flag = await flagRepo.GetAll()
            .FirstOrDefaultAsync(f => f.Feature == request.Feature, cancellationToken);

        if (flag is null)
        {
            await flagRepo.InsertAsync(new FeatureFlag
            {
                Id             = Guid.NewGuid(),
                Feature        = request.Feature,
                StudentEnabled = request.StudentEnabled,
                TeacherEnabled = request.TeacherEnabled
            }, cancellationToken);
        }
        else
        {
            flag.StudentEnabled = request.StudentEnabled;
            flag.TeacherEnabled = request.TeacherEnabled;
            flagRepo.Update(flag);
        }

        // The row is committed after this handler returns. Clearing now means the next
        // read reloads; a request racing the commit could re-cache the old value, which
        // the cache's short lifetime then corrects.
        features.Invalidate();

        return Result.Success();
    }
}
