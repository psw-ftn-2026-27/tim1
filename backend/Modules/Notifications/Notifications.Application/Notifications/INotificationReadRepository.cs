using Shared.Domain;

namespace Notifications.Application.Notifications;

public interface INotificationReadRepository
{
    Task<PageResult<NotificationDto>> GetOfRecipientAsync(Guid recipientId, bool unreadOnly, DateTime readSince, int page, int pageSize);
    Task<UnreadSummaryDto> GetUnreadSummaryAsync(Guid recipientId);
}
