using Microsoft.EntityFrameworkCore;
using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;
using Shared.Domain;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationReadRepository : INotificationReadRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationReadRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<NotificationDto>> GetOfRecipientAsync(Guid recipientId, bool unreadOnly, DateTime readSince, int page, int pageSize)
    {
        var notifications = _dbContext.Notifications.Where(notification =>
            notification.RecipientId == recipientId
            && (notification.ReadAt == null || (!unreadOnly && notification.ReadAt >= readSince)));
        var totalCount = await notifications.CountAsync();

        var items = await notifications
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Type,
                notification.Title,
                notification.Text,
                notification.Link,
                notification.Priority,
                notification.Count,
                notification.Actions
                    .Select(action => new NotificationActionDto(action.Key, action.Label))
                    .ToList(),
                notification.CreatedAt,
                notification.ReadAt,
                notification.ResolvedActionKey))
            .ToListAsync();

        return new PageResult<NotificationDto>(items, totalCount);
    }

    // A grouped notification is one row, so it counts once however many it merged.
    public async Task<UnreadSummaryDto> GetUnreadSummaryAsync(Guid recipientId)
    {
        var unread = _dbContext.Notifications.Where(notification =>
            notification.RecipientId == recipientId && notification.ReadAt == null);

        return new UnreadSummaryDto(
            await unread.CountAsync(),
            await unread.AnyAsync(notification => notification.Priority == NotificationPriority.High));
    }
}
