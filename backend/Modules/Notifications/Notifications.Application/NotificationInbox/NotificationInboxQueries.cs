using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;
using Shared.Domain;

namespace Notifications.Application.NotificationInbox;

public sealed class NotificationInboxQueries
{
    private readonly INotificationReadRepository _notificationReadRepository;

    public NotificationInboxQueries(INotificationReadRepository notificationReadRepository)
    {
        _notificationReadRepository = notificationReadRepository;
    }

    // A notification read longer ago than Notification.KeptAfterRead is no longer shown;
    // the commands that mark notifications as read delete it.
    public Task<PageResult<NotificationDto>> GetNotificationsAsync(Guid userId, bool unreadOnly, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _notificationReadRepository.GetOfRecipientAsync(
            userId, unreadOnly, DateTime.UtcNow - Notification.KeptAfterRead, page, pageSize);
    }

    public Task<UnreadSummaryDto> GetUnreadSummaryAsync(Guid userId)
    {
        return _notificationReadRepository.GetUnreadSummaryAsync(userId);
    }
}
