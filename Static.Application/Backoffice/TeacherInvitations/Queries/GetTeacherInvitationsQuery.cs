using Microsoft.EntityFrameworkCore;
using Static.DateTimeProvider;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.Backoffice.TeacherInvitations.Queries;

/// <summary>
/// Invitations for the admin screen, newest first.
/// <para>
/// <paramref name="Status"/> filters on the stored status. "Expired" is not a status, so
/// it is offered separately through <paramref name="OnlyExpired"/>, which is evaluated
/// against the current time.
/// </para>
/// </summary>
public sealed record GetTeacherInvitationsQuery(
    TeacherInvitationStatus? Status = null,
    bool OnlyExpired = false,
    string? Search = null) : IQuery<List<TeacherInvitationDto>>;

internal sealed class GetTeacherInvitationsQueryHandler(
    IGenericRepository<TeacherInvitation> invitationRepo,
    IDateTimeProvider clock) : IQueryHandler<GetTeacherInvitationsQuery, List<TeacherInvitationDto>>
{
    public async Task<Result<List<TeacherInvitationDto>>> Handle(
        GetTeacherInvitationsQuery request, CancellationToken cancellationToken)
    {
        var now = clock.Now;

        var query = invitationRepo.GetAllNoTracking();

        if (request.Status is not null)
            query = query.Where(i => i.Status == request.Status);

        if (request.OnlyExpired)
            query = query.Where(i => i.Status == TeacherInvitationStatus.Pending && i.ExpiresAt <= now);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(i =>
                i.Email.Contains(term) ||
                (i.FirstName != null && i.FirstName.ToLower().Contains(term)) ||
                (i.LastName  != null && i.LastName.ToLower().Contains(term)));
        }

        var rows = await query
            .OrderByDescending(i => i.CreationTime)
            .ToListAsync(cancellationToken);

        return Result<List<TeacherInvitationDto>>.From(
            rows.Select(r => TeacherInvitationDto.From(r, now)).ToList());
    }
}
