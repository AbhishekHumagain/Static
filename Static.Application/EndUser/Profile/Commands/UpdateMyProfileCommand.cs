using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;
using Static.Domain.Enums;

namespace Static.Application.EndUser.Profile.Commands;

/// <summary>
/// Updates the signed-in user's own name, nickname and phone number.
/// <para>
/// The name is written to Keycloak as well as locally. It has to be: the local row is
/// re-synced from the access token on every sign-in, so a local-only change would be
/// silently reverted the next time they log in.
/// </para>
/// </summary>
public sealed record UpdateMyProfileCommand(
    string FirstName,
    string LastName,
    string? NickName,
    string? PhoneNumber) : ICommand<ProfileDto>;

public sealed class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.NickName).MaximumLength(User.NickNameLength);
        RuleFor(x => x.PhoneNumber).MaximumLength(30)
            .Matches(@"^[0-9+()\-\s]*$")
            .WithMessage("A phone number may contain only digits, spaces and + ( ) -.");
    }
}

internal sealed class UpdateMyProfileCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo,
    IKeycloakAdminService identity,
    INotificationPublisher notifications) : ICommandHandler<UpdateMyProfileCommand, ProfileDto>
{
    public async Task<Result<ProfileDto>> Handle(
        UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        var firstName = request.FirstName.Trim();
        var lastName  = request.LastName.Trim();
        var fullName  = $"{firstName} {lastName}".Trim();
        var nickName  = string.IsNullOrWhiteSpace(request.NickName) ? null : request.NickName.Trim();
        var phone     = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        // NickName carries a unique index, so a clash is checked here to return a clear
        // conflict rather than letting the database raise a constraint violation.
        if (nickName is not null &&
            await userRepo.AnyAsync(u => u.NickName == nickName && u.Id != userId, cancellationToken))
            return ProfileErrors.NickNameTaken(nickName);

        try
        {
            await identity.UpdateUserAsync(
                userId.ToString(), firstName, lastName, ct: cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ProfileErrors.IdentityProviderUnavailable;
        }

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == userId, cancellationToken: cancellationToken);

        if (user is null)
        {
            // First save for a user whose local row was never created.
            user = new User
            {
                Id           = userId,
                EmailAddress = currentUser.UserEmail,
                // StaticRole.SuperAdmin is 0, so an absent role claim must not fall
                // through to it by default.
                Role         = currentUser.UserRoleOrNull ?? StaticRole.Student
            };
            ApplyTo(user);
            await userRepo.InsertAsync(user, cancellationToken);
        }
        else
        {
            ApplyTo(user);
            userRepo.Update(user);
        }

        await notifications.PublishAsync(
            NotificationMessage.For(
                userId,
                NotificationType.ProfileUpdated,
                "Your profile was updated",
                $"Your details were changed to {fullName}.",
                link: "/profile"),
            cancellationToken);

        return Result<ProfileDto>.From(ProfileDto.From(user, currentUser.Username() ?? string.Empty));

        void ApplyTo(User target)
        {
            target.FullName    = fullName;
            target.NickName    = nickName;
            target.PhoneNumber = phone;
        }
    }
}
