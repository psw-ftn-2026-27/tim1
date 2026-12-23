using Notifications.Domain.NotificationPreferences;

namespace Notifications.Application.NotificationPreferences;

public interface INotificationPreferenceRepository
{
    Task<NotificationPreference?> GetByUserIdAsync(Guid userId);
    void Add(NotificationPreference preference);
}
