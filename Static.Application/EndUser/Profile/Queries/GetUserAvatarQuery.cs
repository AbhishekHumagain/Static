using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Profile.Queries;

/// <summary>An avatar's bytes, for serving as an image.</summary>
public sealed record UserAvatarDto(byte[] Content, string ContentType);

/// <summary>
/// Fetches a user's avatar by id.
/// <para>
/// Unlike the rest of the profile endpoints this one addresses another user, because an
/// avatar has to be reachable from an <c>&lt;img&gt;</c> tag — which cannot carry a bearer
/// token. The id is the unguessable Keycloak subject, and the response contains nothing
/// but the picture.
/// </para>
/// </summary>
public sealed record GetUserAvatarQuery(Guid UserId) : IQuery<UserAvatarDto>;

internal sealed class GetUserAvatarQueryHandler(
    IGenericRepository<UserAvatar> avatarRepo) : IQueryHandler<GetUserAvatarQuery, UserAvatarDto>
{
    public async Task<Result<UserAvatarDto>> Handle(
        GetUserAvatarQuery request, CancellationToken cancellationToken)
    {
        var avatar = await avatarRepo.FirstOrDefaultAsync(
            a => a.Id == request.UserId, asNoTracking: true, cancellationToken: cancellationToken);

        return avatar is null
            ? ProfileErrors.AvatarNotFound
            : Result<UserAvatarDto>.From(new UserAvatarDto(avatar.Content, avatar.ContentType));
    }
}
