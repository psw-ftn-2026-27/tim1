using Microsoft.EntityFrameworkCore;
using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Notification?> GetByIdAsync(Guid id)
    {
        return _dbContext.Notifications.FirstOrDefaultAsync(notification => notification.Id == id);
    }

    public Task<Notification?> GetUnreadInGroupAsync(Guid recipientId, string groupKey)
    {
        return _dbContext.Notifications.FirstOrDefaultAsync(notification =>
            notification.RecipientId == recipientId
            && notification.GroupKey == groupKey
            && notification.ReadAt == null);
    }

    public Task<List<Notification>> GetUnreadOfRecipientAsync(Guid recipientId)
    {
        return _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId && notification.ReadAt == null)
            .ToListAsync();
    }

    public Task<List<Notification>> GetReadBeforeAsync(Guid recipientId, DateTime readBefore)
    {
        return _dbContext.Notifications
            .Where(notification => notification.RecipientId == recipientId && notification.ReadAt < readBefore)
            .ToListAsync();
    }

    public void Add(Notification notification)
    {
        _dbContext.Notifications.Add(notification);
    }

    public void Remove(Notification notification)
    {
        _dbContext.Notifications.Remove(notification);
    }
}
