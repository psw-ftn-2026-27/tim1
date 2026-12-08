using Notifications.Application.Notifications;
using Notifications.Application.NotificationSending;
using Notifications.Contracts;

namespace Notifications.Application;

/// <summary>
/// The single entry point other modules reach Notifications through. It translates the contract
/// into Notifications' own types, so no type from Contracts travels further into the module.
/// </summary>
public sealed class NotificationsApi : INotificationsApi
{
    private readonly NotificationSendingService _notificationSendingService;

    public NotificationsApi(NotificationSendingService notificationSendingService)
    {
        _notificationSendingService = notificationSendingService;
    }

    public Task SendAsync(NotificationRequest request)
    {
        return _notificationSendingService.SendAsync(new SendNotificationDto(
            request.RecipientIds,
            ContractTypes.ToDomain(request.Type),
            request.Title,
            request.Text,
            request.Link,
            ContractTypes.ToDomain(request.Priority),
            request.GroupKey,
            request.ReferenceId,
            (request.Actions ?? [])
                .Select(action => new NotificationActionDto(action.Key, action.Label))
                .ToList()));
    }
}
