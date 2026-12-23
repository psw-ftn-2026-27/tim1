using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationPreferences;

/// <summary>One switch in the settings. A mandatory type is always enabled and cannot be turned off.</summary>
public sealed record NotificationTypePreferenceDto(
    NotificationType Type,
    bool Enabled,
    bool Mandatory);
