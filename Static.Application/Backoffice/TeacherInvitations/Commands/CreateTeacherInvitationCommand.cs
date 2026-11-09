using FluentValidation;
using Microsoft.Extensions.Options;
using Static.Application.Common.Email;
using Static.Application.Common.Invitations;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Identity.Services;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.TeacherInvitations.Commands;

/// <summary>
/// Issues an invitation for one person to create a Teacher account, and emails them a
/// single-use link. Administrators only — this is the sole route to a Teacher role.
/// </summary>
public sealed record CreateTeacherInvitationCommand(
    string Email,
    string? FirstName,
    string? LastName,
    string? Note) : ICommand<TeacherInvitationIssuedDto>;

public sealed class CreateTeacherInvitationCommandValidator : AbstractValidator<CreateTeacherInvitationCommand>
{
    public CreateTeacherInvitationCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(TeacherInvitation.EmailLength);
        RuleFor(x => x.FirstName).MaximumLength(TeacherInvitation.NameLength);
        RuleFor(x => x.LastName).MaximumLength(TeacherInvitation.NameLength);
        RuleFor(x => x.Note).MaximumLength(TeacherInvitation.NoteLength);
    }
}

internal sealed class CreateTeacherInvitationCommandHandler(
    IGenericRepository<TeacherInvitation> invitationRepo,
    IGenericRepository<User> userRepo,
    IKeycloakAdminService identity,
    IInvitationTokenService tokens,
    IEmailSender emailSender,
    IOptions<InvitationOptions> invitationOptions,
    IDateTimeProvider clock) : ICommandHandler<CreateTeacherInvitationCommand, TeacherInvitationIssuedDto>
{
    private readonly InvitationOptions _opt = invitationOptions.Value;

    public async Task<Result<TeacherInvitationIssuedDto>> Handle(
        CreateTeacherInvitationCommand request, CancellationToken cancellationToken)
    {
        // Addresses are compared case-insensitively, so they are stored normalised rather
        // than relying on every call site to remember.
        var email = request.Email.Trim().ToLowerInvariant();
        var now   = clock.Now;

        if (await userRepo.AnyAsync(u => u.EmailAddress == email, cancellationToken))
            return TeacherInvitationErrors.AccountExists(email);

        // Keycloak is the authority on which accounts exist; the local table can lag it.
        try
        {
            if (await identity.EmailExistsAsync(email, cancellationToken))
                return TeacherInvitationErrors.AccountExists(email);
        }
        catch (HttpRequestException)
        {
            return TeacherInvitationErrors.IdentityProviderUnavailable;
        }

        var outstanding = await invitationRepo.FirstOrDefaultAsync(
            i => i.Email == email &&
                 i.Status == TeacherInvitationStatus.Pending &&
                 i.ExpiresAt > now, cancellationToken: cancellationToken);

        if (outstanding is not null)
            return TeacherInvitationErrors.AlreadyInvited(email);

        var (rawToken, tokenHash) = tokens.Create();

        var invitation = new TeacherInvitation
        {
            Email     = email,
            FirstName = request.FirstName?.Trim(),
            LastName  = request.LastName?.Trim(),
            TokenHash = tokenHash,
            ExpiresAt = now.AddHours(_opt.ExpiryHours),
            Status    = TeacherInvitationStatus.Pending,
            Note      = request.Note?.Trim()
        };

        await invitationRepo.InsertAsync(invitation, cancellationToken);

        var acceptUrl = _opt.BuildAcceptUrl(rawToken);

        // Sent before the unit of work commits. If the commit then fails the recipient
        // holds a link that resolves to nothing and is told the invitation is invalid —
        // noise, but harmless, and it keeps the admin's response honest about delivery.
        var delivery = await emailSender.SendAsync(
            TeacherInvitationEmail.Build(email, invitation.FirstName, acceptUrl, invitation.ExpiresAt),
            cancellationToken);

        if (delivery.Delivered)
        {
            // No Update() call: the entity is tracked as Added, and Update() would flip it
            // to Modified — issuing an UPDATE for a row that does not exist yet. Mutating
            // the tracked instance is enough; the values land in the INSERT.
            invitation.LastSentAt = now;
            invitation.SendCount  = 1;
        }

        return Result<TeacherInvitationIssuedDto>.From(
            new TeacherInvitationIssuedDto(
                TeacherInvitationDto.From(invitation, now),
                acceptUrl,
                delivery.Delivered,
                delivery.Detail));
    }
}
