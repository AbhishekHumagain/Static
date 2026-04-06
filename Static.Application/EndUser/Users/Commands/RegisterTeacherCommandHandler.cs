using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Users.Commands;

internal sealed class RegisterTeacherCommandHandler(IKeycloakAdminService adminService)
    : ICommandHandler<RegisterTeacherCommand, string>
{
    private const string TeacherRole = "Teacher";

    public async Task<Result<string>> Handle(RegisterTeacherCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await adminService.CreateUserAsync(
                request.Username,
                request.Email,
                request.FirstName,
                request.LastName,
                request.Password,
                TeacherRole,
                cancellationToken);

            return Result<string>.From(userId);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
        {
            return UserErrors.AlreadyExists(request.Username);
        }
        catch (HttpRequestException)
        {
            return UserErrors.IdentityProviderUnavailable;
        }
    }
}
