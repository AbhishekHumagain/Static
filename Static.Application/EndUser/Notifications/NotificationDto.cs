using Static.Domain.Entities;

namespace Static.Application.EndUser.Notifications;

/// <summary>One notification as the bell shows it.</summary>
public sealed record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string? Message,
    string? Link,
    bool IsSeen,
    DateTime CreatedAt)
{
    public static NotificationDto From(UserNotification n) =>
        new(n.Id, n.Type.ToString(), n.Title, n.Message, n.Link, n.IsSeen, n.CreationTime);
}

/// <summary>
/// A page of notifications plus the unread count.
/// <para>
/// The count covers everything unread, not just this page — it drives the badge, which
/// must not change as the user scrolls.
/// </para>
/// </summary>
public sealed record NotificationPageDto(
    List<NotificationDto> Data,
    int Total,
    int UnreadCount);
