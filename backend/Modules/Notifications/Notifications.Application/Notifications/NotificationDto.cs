using Notifications.Domain.Notifications;

namespace Notifications.Application.Notifications;

/// <summary>
/// A notification as the user sees it, in the list and when it arrives live. Count above 1
/// means similar notifications were merged into it; ResolvedActionKey is the action the user chose.
/// </summary>
public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Text,
    string? Link,
    NotificationPriority Priority,
    int Count,
    List<NotificationActionDto> Actions,
    DateTime CreatedAt,
    DateTime? ReadAt,
    string? ResolvedActionKey);
