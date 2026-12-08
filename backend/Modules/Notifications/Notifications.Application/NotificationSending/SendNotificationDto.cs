using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSending;

public sealed record SendNotificationDto(
    List<Guid> RecipientIds,
    NotificationType Type,
    string Title,
    string Text,
    string? Link,
    NotificationPriority Priority,
    string? GroupKey,
    Guid? ReferenceId,
    List<NotificationActionDto> Actions);
