using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Backoffice.TeacherInvitations;
using Static.Application.Common.Invitations;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;
using Static.Application.Common.Notifications.Delivery;

namespace Static.Application.EndUser.Invitations.Commands;

/// <summary>
/// Redeems an invitation token and creates the Teacher account.
/// <para>
/// This is the only path to a Teacher role. The email is taken from the invitation, never
/// from the request, so a token cannot be used to create an account for a different
/// address. The invitee chooses their own username and password; the names are prefilled
/// from the invitation but may be corrected.
/// </para>
/// </summary>
public sealed record AcceptTeacherInvitationCommand(
    string Token,
    string Username,
    string FirstName,
    string LastName,
    string Password) : ICommand<string>;

public sealed class AcceptTeacherInvitationCommandValidator : AbstractValidator<AcceptTeacherInvitationCommand>
{
    public AcceptTeacherInvitationCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.Username)
            .NotEmpty()
            .MaximumLength(150)
            .Matches("^[A-Za-z0-9._-]+$")
            .WithMessage("Username may contain only letters, numbers, dots, hyphens and underscores.");
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(TeacherInvitation.NameLength);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(TeacherInvitation.NameLength);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .WithMessage("Choose a password of at least 8 characters.");
    }
}

internal sealed class AcceptTeacherInvitationCommandHandler(
    IGenericRepository<TeacherInvitation> invitationRepo,
    IGenericRepository<User> userRepo,
    IKeycloakAdminService identity,
    IInvitationTokenService tokens,
    INotificationPublisher notifications,
    IDateTimeProvider clock) : ICommandHandler<AcceptTeacherInvitationCommand, string>
{
    private const string TeacherRole = nameof(StaticRole.Teacher);

    public async Task<Result<string>> Handle(
        AcceptTeacherInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(request.Token);
        var now  = clock.Now;

        var invitation = await invitationRepo.FirstOrDefaultAsync(
            i => i.TokenHash == hash, cancellationToken: cancellationToken);

        if (invitation is null || !invitation.IsRedeemable(now))
            return TeacherInvitationErrors.InvalidToken;

        // Claim the invitation before creating anything. Two requests with the same token
        // could otherwise both pass the check above and each create a teacher account.
        // The UPDATE takes the row lock; whichever request is second waits for the first
        // to finish and then matches no row. It runs in this request's transaction, so
        // any failure below hands the invitation back.
        var claimed = await invitationRepo.GetAll()
            .Where(i => i.Id == invitation.Id && i.Status == TeacherInvitationStatus.Pending)
            .ExecuteUpdateAsync(
                set => set.SetProperty(i => i.Status, TeacherInvitationStatus.Accepted), cancellationToken);

        if (claimed == 0)
            return TeacherInvitationErrors.InvalidToken;

        var firstName = request.FirstName.Trim();
        var lastName  = request.LastName.Trim();

        string userId;
        try
        {
            // Keycloak owns the credential, so the account is created there first. If the
            // unit of work below fails, the Keycloak user survives without a local row —
            // the next sign-in's user sync repairs that, whereas the reverse (a local row
            // with no way to sign in) could not be repaired automatically.
            userId = await identity.CreateUserAsync(
                request.Username,
                invitation.Email,
                firstName,
                lastName,
                request.Password,
                TeacherRole,
                cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
        {
            return TeacherInvitationErrors.UsernameTaken(request.Username);
        }
        catch (HttpRequestException)
        {
            return TeacherInvitationErrors.IdentityProviderUnavailable;
        }

        await userRepo.InsertAsync(new User
        {
            // The local id mirrors the Keycloak user id, which is what tokens carry as
            // 'sub' and what audit fields reference.
            Id           = Guid.Parse(userId),
            FullName     = $"{firstName} {lastName}".Trim(),
            EmailAddress = invitation.Email,
            Role         = StaticRole.Teacher,
            IsEmailConfirmed = true   // proven by their having received the invitation
        }, cancellationToken);

        invitation.Status         = TeacherInvitationStatus.Accepted;
        invitation.AcceptedAt     = now;
        invitation.AcceptedUserId = Guid.Parse(userId);
        invitationRepo.Update(invitation);

        // Tell the administrator who issued it. CreatorUserId is null only for an
        // invitation created outside a request context, so the notification is skipped
        // rather than guessed at.
        if (invitation.CreatorUserId is { } invitedBy)
        {
            await notifications.PublishAsync(
                NotificationMessage.For(
                    invitedBy,
                    NotificationType.InvitationAccepted,
                    $"{firstName} {lastName} accepted your invitation",
                    $"{invitation.Email} now has a teacher account.",
                    link: "/admin/invitations"),
                cancellationToken);
        }

        return Result<string>.From(userId);
    }
}
