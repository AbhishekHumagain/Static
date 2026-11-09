using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.TeacherInvitations.Commands;

/// <summary>
/// Withdraws a pending invitation so its link stops working.
/// <para>
/// The row is kept rather than deleted: it records that someone was invited and the
/// invitation was pulled, and its token hash stays reserved so the same token can never
/// be issued again.
/// </para>
/// </summary>
public sealed record RevokeTeacherInvitationCommand(Guid Id) : ICommand;

internal sealed class RevokeTeacherInvitationCommandHandler(
    IGenericRepository<TeacherInvitation> invitationRepo) : ICommandHandler<RevokeTeacherInvitationCommand>
{
    public async Task<Result> Handle(
        RevokeTeacherInvitationCommand request, CancellationToken cancellationToken)
    {
        var invitation = await invitationRepo.FirstOrDefaultAsync(
            i => i.Id == request.Id, cancellationToken: cancellationToken);

        if (invitation is null)
            return TeacherInvitationErrors.NotFound(request.Id);

        if (invitation.Status != TeacherInvitationStatus.Pending)
            return TeacherInvitationErrors.NotPending(invitation.Status.ToString());

        invitation.Status = TeacherInvitationStatus.Revoked;
        // The token hash is intentionally left in place so it stays reserved.
        invitationRepo.Update(invitation);

        return Result.Success();
    }
}
