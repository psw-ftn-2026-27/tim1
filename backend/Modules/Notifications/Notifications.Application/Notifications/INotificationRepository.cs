using Notifications.Domain.Notifications;

namespace Notifications.Application.Notifications;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id);
    Task<Notification?> GetUnreadInGroupAsync(Guid recipientId, string groupKey);
    Task<List<Notification>> GetUnreadOfRecipientAsync(Guid recipientId);
    Task<List<Notification>> GetReadBeforeAsync(Guid recipientId, DateTime readBefore);
    void Add(Notification notification);
    void Remove(Notification notification);
}
