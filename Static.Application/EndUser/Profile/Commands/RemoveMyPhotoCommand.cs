using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Profile.Commands;

/// <summary>Removes the signed-in user's avatar, falling back to their initials.</summary>
public sealed record RemoveMyPhotoCommand : ICommand<ProfileDto>;

internal sealed class RemoveMyPhotoCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo,
    IGenericRepository<UserAvatar> avatarRepo) : ICommandHandler<RemoveMyPhotoCommand, ProfileDto>
{
    public async Task<Result<ProfileDto>> Handle(
        RemoveMyPhotoCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        var avatar = await avatarRepo.FirstOrDefaultAsync(
            a => a.Id == userId, cancellationToken: cancellationToken);

        // Hard-deleted rather than soft-deleted: the user asked for the image to be gone,
        // and a soft-deleted row would keep the bytes and block the next insert on the
        // same primary key.
        if (avatar is not null)
            await avatarRepo.HardDeleteAsync(avatar, cancellationToken);

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == userId, cancellationToken: cancellationToken);

        if (user is not null)
        {
            user.PhotoUrl = null;
            userRepo.Update(user);
        }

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
