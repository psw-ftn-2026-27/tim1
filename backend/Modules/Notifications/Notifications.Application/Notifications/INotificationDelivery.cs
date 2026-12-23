namespace Notifications.Application.Notifications;

/// <summary>
/// Pushes to every open connection of a user. Declared here and implemented with SignalR in
/// Notifications.Api, so the application layer does not depend on SignalR. A user without an
/// open connection simply gets nothing; the stored notifications wait for the next sign-in.
/// </summary>
public interface INotificationDelivery
{
    Task DeliverNotificationAsync(Guid userId, NotificationDto notification);
    Task DeliverUnreadSummaryAsync(Guid userId, UnreadSummaryDto summary);
}
