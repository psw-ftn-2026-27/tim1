using Microsoft.EntityFrameworkCore;
using Notifications.Application.NotificationPreferences;
using Notifications.Domain.NotificationPreferences;

namespace Notifications.Infrastructure.Persistence.NotificationPreferences;

internal sealed class NotificationPreferenceRepository : INotificationPreferenceRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationPreferenceRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<NotificationPreference?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.NotificationPreferences.FirstOrDefaultAsync(preference => preference.UserId == userId);
    }

    public void Add(NotificationPreference preference)
    {
        _dbContext.NotificationPreferences.Add(preference);
    }
}
