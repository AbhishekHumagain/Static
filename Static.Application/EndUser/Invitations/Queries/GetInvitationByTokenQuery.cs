using Static.Application.Backoffice.TeacherInvitations;
using Static.Application.Common.Invitations;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Invitations.Queries;

/// <summary>
/// Looks up an invitation from the token in the link, so the acceptance page can show
/// who it is for before anything is created. Anonymous by necessity — the invitee has no
/// account yet.
/// </summary>
public sealed record GetInvitationByTokenQuery(string Token) : IQuery<InvitationPreviewDto>;

internal sealed class GetInvitationByTokenQueryHandler(
    IGenericRepository<TeacherInvitation> invitationRepo,
    IInvitationTokenService tokens,
    IDateTimeProvider clock) : IQueryHandler<GetInvitationByTokenQuery, InvitationPreviewDto>
{
    public async Task<Result<InvitationPreviewDto>> Handle(
        GetInvitationByTokenQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return TeacherInvitationErrors.InvalidToken;

        // Only the hash is stored, so the incoming token is hashed and matched on that.
        var hash = tokens.Hash(request.Token);

        var invitation = await invitationRepo.FirstOrDefaultAsync(
            i => i.TokenHash == hash, cancellationToken: cancellationToken);

        // One error for every failure mode — unknown, revoked, accepted or expired — so an
        // anonymous caller cannot tell them apart and probe for live invitations.
        if (invitation is null || !invitation.IsRedeemable(clock.Now))
            return TeacherInvitationErrors.InvalidToken;

        return Result<InvitationPreviewDto>.From(
            new InvitationPreviewDto(
                invitation.Email,
                invitation.FirstName,
                invitation.LastName,
                invitation.ExpiresAt));
    }
}
