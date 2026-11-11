using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Notifications.Queries;

/// <summary>
/// The signed-in user's notifications, newest first.
/// </summary>
/// <param name="UnreadOnly">Restrict to unread.</param>
/// <param name="Skip">Rows to skip.</param>
/// <param name="Take">Page size, capped server-side.</param>
public sealed record GetMyNotificationsQuery(
    bool UnreadOnly = false,
    int Skip = 0,
    int Take = 20) : IQuery<NotificationPageDto>;

internal sealed class GetMyNotificationsQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<UserNotification> notificationRepo)
    : IQueryHandler<GetMyNotificationsQuery, NotificationPageDto>
{
    /// <summary>Caps the page so a caller cannot ask for the whole table.</summary>
    private const int MaxTake = 100;

    public async Task<Result<NotificationPageDto>> Handle(
        GetMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserIdOrNull is not { } userId)
            return NotificationErrors.NotSignedIn;

        var take = Math.Clamp(request.Take, 1, MaxTake);
        var skip = Math.Max(request.Skip, 0);

        // Scoped to the caller's own id — there is no parameter that could widen this.
        var mine = notificationRepo.GetAllNoTracking().Where(n => n.UserId == userId);

        var total  = await mine.CountAsync(cancellationToken);
        var unread = await mine.CountAsync(n => !n.IsSeen, cancellationToken);

        var rows = await (request.UnreadOnly ? mine.Where(n => !n.IsSeen) : mine)
            .OrderByDescending(n => n.CreationTime)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return Result<NotificationPageDto>.From(
            new NotificationPageDto(
                rows.Select(NotificationDto.From).ToList(),
                total,
                unread));
    }
}
