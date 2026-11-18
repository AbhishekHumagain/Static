using System.Net;
using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Enums;

namespace Static.Application.EndUser.Profile.Commands;

/// <summary>
/// Changes the signed-in user's password.
/// <para>
/// The current password is re-verified against Keycloak first. The caller already holds a
/// valid access token, but a token can be a stale tab or a stolen one — requiring the
/// existing password is what stops a hijacked session from locking the owner out.
/// </para>
/// <para>
/// Marked <see cref="INonTransactionalCommand"/>: the password lives only in Keycloak, so
/// there is nothing to commit, and two sequential calls to an external service should not
/// hold a database transaction open.
/// </para>
/// </summary>
public sealed record ChangeMyPasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand, INonTransactionalCommand;

public sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8)
            .WithMessage("Choose a new password of at least 8 characters.");
    }
}

internal sealed class ChangeMyPasswordCommandHandler(
    ICurrentUserService currentUser,
    IKeycloakService keycloak,
    IKeycloakAdminService identity,
    INotificationPublisher notifications) : ICommandHandler<ChangeMyPasswordCommand>
{
    public async Task<Result> Handle(
        ChangeMyPasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        if (request.CurrentPassword == request.NewPassword)
            return ProfileErrors.SamePassword;

        // Verified by asking Keycloak for a token with the supplied credentials — the
        // only way to check a password we deliberately never store or see. This needs the
        // real username: signing in as anything else fails, which would reject every
        // correct password.
        if (currentUser.Username() is not { } username)
            return ProfileErrors.UsernameUnavailable;

        try
        {
            var verification = await keycloak.LoginAsync(username, request.CurrentPassword, cancellationToken);

            // That sign-in was only a way to test the password, but it opened a real
            // session. Close it, or every password change leaves one behind.
            await CloseVerificationSessionAsync(verification.RefreshToken, cancellationToken);
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
        {
            return ProfileErrors.CurrentPasswordWrong;
        }
        catch (HttpRequestException)
        {
            return ProfileErrors.IdentityProviderUnavailable;
        }

        try
        {
            await identity.SetPasswordAsync(userId.ToString(), request.NewPassword, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ProfileErrors.IdentityProviderUnavailable;
        }

        // Raised after the change succeeded, so it can never report one that did not
        // happen. NotificationType.PasswordChanged is a security notice, so it is emailed
        // regardless of the user's notification preferences.
        await notifications.PublishAsync(
            NotificationMessage.For(
                userId,
                NotificationType.PasswordChanged,
                "Your password was changed",
                "If this wasn't you, reset your password now and tell your administrator.",
                link: "/profile"),
            cancellationToken);

        return Result.Success();
    }

    private async Task CloseVerificationSessionAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;

        try
        {
            await keycloak.LogoutAsync(refreshToken, ct);
        }
        catch (HttpRequestException)
        {
            // The password was correct, which is all this step was for. A session that
            // could not be closed expires on its own.
        }
    }
}
