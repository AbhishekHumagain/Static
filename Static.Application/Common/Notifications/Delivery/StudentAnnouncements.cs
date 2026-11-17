using Microsoft.EntityFrameworkCore;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Common.Notifications.Delivery;

/// <summary>Announcements that go to every student, such as newly published content.</summary>
public static class StudentAnnouncements
{
    /// <summary>
    /// Sends one notification to each student — one message each, so every recipient
    /// keeps an independent read state.
    /// <para>
    /// Call it only on the transition into published: re-publishing something that is
    /// already public must not notify everyone a second time.
    /// </para>
    /// </summary>
    public static async Task PublishToStudentsAsync(
        this INotificationPublisher notifications,
        IGenericRepository<User> userRepo,
        NotificationType type,
        string title,
        string? message,
        string? link,
        CancellationToken ct = default)
    {
        var studentIds = await userRepo.GetAllNoTracking()
            .Where(u => u.Role == StaticRole.Student)
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (studentIds.Count == 0) return;

        await notifications.PublishManyAsync(
            studentIds.Select(id => NotificationMessage.For(id, type, title, message, link)),
            ct);
    }
}
