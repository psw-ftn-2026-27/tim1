using Microsoft.AspNetCore.SignalR;
using Notifications.Application.Notifications;

namespace Notifications.Api;

internal sealed class HubNotificationDelivery : INotificationDelivery
{
    private readonly IHubContext<NotificationsHub> _hubContext;

    public HubNotificationDelivery(IHubContext<NotificationsHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task DeliverNotificationAsync(Guid userId, NotificationDto notification)
    {
        return _hubContext.Clients.User(userId.ToString()).SendAsync("notificationReceived", notification);
    }

    public Task DeliverUnreadSummaryAsync(Guid userId, UnreadSummaryDto summary)
    {
        return _hubContext.Clients.User(userId.ToString()).SendAsync("unreadCountChanged", summary);
    }
}
