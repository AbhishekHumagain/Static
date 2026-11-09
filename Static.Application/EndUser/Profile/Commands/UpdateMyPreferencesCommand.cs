using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.Helper.Constants;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Profile.Commands;

/// <summary>
/// Updates the signed-in user's language and notification preferences. Local only —
/// these settings have no Keycloak counterpart.
/// </summary>
public sealed record UpdateMyPreferencesCommand(
    StaticConstants.Localization Localization,
    bool IsEmailNotificationEnabled,
    bool IsPushNotificationEnabled) : ICommand<ProfileDto>;

public sealed class UpdateMyPreferencesCommandValidator : AbstractValidator<UpdateMyPreferencesCommand>
{
    public UpdateMyPreferencesCommandValidator()
    {
        // Rejects a value outside the enum, which model binding would otherwise accept.
        RuleFor(x => x.Localization).IsInEnum();
    }
}

internal sealed class UpdateMyPreferencesCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<User> userRepo) : ICommandHandler<UpdateMyPreferencesCommand, ProfileDto>
{
    public async Task<Result<ProfileDto>> Handle(
        UpdateMyPreferencesCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return ProfileErrors.NotSignedIn;

        var user = await userRepo.FirstOrDefaultAsync(
            u => u.Id == userId, cancellationToken: cancellationToken);

        if (user is null)
        {
            user = new User
            {
                Id           = userId,
                FullName     = currentUser.GetClaimValue("name"),
                EmailAddress = currentUser.UserEmail,
                // StaticRole.SuperAdmin is 0, so an absent role claim must not fall
                // through to it by default.
                Role         = currentUser.UserRoleOrNull ?? StaticRole.Student
            };
            Apply(user);
            await userRepo.InsertAsync(user, cancellationToken);
        }
        else
        {
            Apply(user);
            userRepo.Update(user);
        }

        return Result<ProfileDto>.From(ProfileDto.From(user, currentUser.Username() ?? string.Empty));

        void Apply(User target)
        {
            target.Localization               = request.Localization;
            target.IsEmailNotificationEnabled = request.IsEmailNotificationEnabled;
            target.IsPushNotificationEnabled  = request.IsPushNotificationEnabled;
        }
    }
}
