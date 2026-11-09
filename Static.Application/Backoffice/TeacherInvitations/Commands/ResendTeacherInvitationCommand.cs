using Microsoft.Extensions.Options;
using Static.Application.Common.Email;
using Static.Application.Common.Invitations;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.TeacherInvitations.Commands;

/// <summary>
/// Sends a pending invitation again, with a fresh token and expiry.
/// <para>
/// A new token is minted rather than resending the old one, which invalidates any
/// earlier link. That is the point: if the first email went to the wrong place or was
/// forwarded, resending must not leave two live ways in. It also lets an invitation that
/// has run out of time be revived without issuing a second row for the same person.
/// </para>
/// </summary>
public sealed record ResendTeacherInvitationCommand(Guid Id) : ICommand<TeacherInvitationIssuedDto>;

internal sealed class ResendTeacherInvitationCommandHandler(
    IGenericRepository<TeacherInvitation> invitationRepo,
    IInvitationTokenService tokens,
    IEmailSender emailSender,
    IOptions<InvitationOptions> invitationOptions,
    IDateTimeProvider clock) : ICommandHandler<ResendTeacherInvitationCommand, TeacherInvitationIssuedDto>
{
    private readonly InvitationOptions _opt = invitationOptions.Value;

    public async Task<Result<TeacherInvitationIssuedDto>> Handle(
        ResendTeacherInvitationCommand request, CancellationToken cancellationToken)
    {
        var invitation = await invitationRepo.FirstOrDefaultAsync(
            i => i.Id == request.Id, cancellationToken: cancellationToken);

        if (invitation is null)
            return TeacherInvitationErrors.NotFound(request.Id);

        // Accepted and revoked are terminal. Expired is not: a lapsed invitation is still
        // Pending, and resending is exactly how an admin revives it.
        if (invitation.Status != TeacherInvitationStatus.Pending)
            return TeacherInvitationErrors.NotPending(invitation.Status.ToString());

        var now = clock.Now;
        var (rawToken, tokenHash) = tokens.Create();

        invitation.TokenHash = tokenHash;
        invitation.ExpiresAt = now.AddHours(_opt.ExpiryHours);

        var acceptUrl = _opt.BuildAcceptUrl(rawToken);

        var delivery = await emailSender.SendAsync(
            TeacherInvitationEmail.Build(
                invitation.Email, invitation.FirstName, acceptUrl, invitation.ExpiresAt),
            cancellationToken);

        if (delivery.Delivered)
        {
            invitation.LastSentAt = now;
            invitation.SendCount += 1;
        }

        invitationRepo.Update(invitation);

        return Result<TeacherInvitationIssuedDto>.From(
            new TeacherInvitationIssuedDto(
                TeacherInvitationDto.From(invitation, now),
                acceptUrl,
                delivery.Delivered,
                delivery.Detail));
    }
}
