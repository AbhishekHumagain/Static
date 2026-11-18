using Static.Application.Common.CurrentUserService;
using Static.Application.EndUser.Users;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Users.Commands;

internal sealed class DeleteUserCommandHandler(
    IKeycloakAdminService adminService,
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo)
    : ICommandHandler<DeleteUserCommand>
{
    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        // An account id is always a GUID. Anything else is not a user, and it is about to
        // become part of a Keycloak admin URL.
        if (!Guid.TryParse(request.UserId, out var userId))
            return UserErrors.NotFound;

        // An administrator deleting their own account would be signed out of an account
        // that no longer exists, and if they were the only one, nobody could administer
        // the platform afterwards.
        if (userId == currentUser.UserId)
            return UserErrors.CannotDeleteSelf;

        try
        {
            await adminService.DeleteUserAsync(userId.ToString(), cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Already gone from Keycloak; still tidy up the local record below.
        }
        catch (HttpRequestException)
        {
            return UserErrors.IdentityProviderUnavailable;
        }

        // The local mirror of the account. Without this the dashboard kept counting, and
        // announcements kept being addressed to, someone who can no longer sign in.
        await userRepo.DeleteAsync(u => u.Id == userId, cancellationToken);

        return Result.Success();
    }
}
