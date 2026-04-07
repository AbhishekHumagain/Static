using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Users.Commands;

internal sealed class RegisterStudentCommandHandler(IKeycloakAdminService adminService)
    : ICommandHandler<RegisterStudentCommand, string>
{
    private const string StudentRole = "Student";

    public async Task<Result<string>> Handle(RegisterStudentCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await adminService.CreateUserAsync(
                request.Username,
                request.Email,
                request.FirstName,
                request.LastName,
                request.Password,
                StudentRole,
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
