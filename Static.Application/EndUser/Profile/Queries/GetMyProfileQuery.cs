using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Profile.Queries;

/// <summary>The signed-in user's own profile.</summary>
public sealed record GetMyProfileQuery : IQuery<ProfileDto>;

internal sealed class GetMyProfileQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo) : IQueryHandler<GetMyProfileQuery, ProfileDto>
{
    public async Task<Result<ProfileDto>> Handle(
        GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == userId, asNoTracking: true, cancellationToken: cancellationToken);

        // A query must not write, so a user with no local row yet gets a profile derived
        // from their token. The first save creates the row.
        return Result<ProfileDto>.From(
            user is null
                ? ProfileDto.FromClaims(
                    userId,
                    currentUser.Username() ?? string.Empty,
                    currentUser.UserEmail,
                    currentUser.GetClaimValue("name"),
                    currentUser.UserRole.ToString())
                : ProfileDto.From(user, currentUser.Username() ?? string.Empty));
    }
}
