using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationPreferences;

public sealed record SetTypeEnabledDto(
    NotificationType Type,
    bool Enabled);
