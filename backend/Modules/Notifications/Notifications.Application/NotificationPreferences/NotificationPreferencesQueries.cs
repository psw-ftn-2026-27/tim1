using Notifications.Domain.NotificationPreferences;
using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationPreferences;

public sealed class NotificationPreferencesQueries
{
    private readonly INotificationPreferenceRepository _notificationPreferenceRepository;

    public NotificationPreferencesQueries(INotificationPreferenceRepository notificationPreferenceRepository)
    {
        _notificationPreferenceRepository = notificationPreferenceRepository;
    }

    /// <summary>A user who never changed a setting has the preference of a new user: every type enabled.</summary>
    public async Task<List<NotificationTypePreferenceDto>> GetPreferencesAsync(Guid userId)
    {
        var preference = await _notificationPreferenceRepository.GetByUserIdAsync(userId)
            ?? new NotificationPreference(userId);

        return Enum.GetValues<NotificationType>()
            .Select(type => new NotificationTypePreferenceDto(
                type,
                preference.IsEnabled(type),
                NotificationPreference.IsMandatory(type)))
            .ToList();
    }
}
