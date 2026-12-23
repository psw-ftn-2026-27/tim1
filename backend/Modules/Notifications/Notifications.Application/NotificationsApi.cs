using Microsoft.Extensions.Logging;
using Notifications.Application.Notifications;
using Notifications.Application.NotificationSending;
using Notifications.Contracts;

namespace Notifications.Application;

/// <summary>
/// The single entry point other modules reach Notifications through. It translates the contract
/// into Notifications' own types, so no type from Contracts travels further into the module.
/// A failed send is logged and swallowed here, because the sending module has already saved its
/// change: a notification that cannot be stored or delivered must not turn that success into a 500.
/// This is the one try/catch in the application layers (see backend/AGENTS.md).
/// </summary>
public sealed class NotificationsApi : INotificationsApi
{
    private readonly NotificationSendingService _notificationSendingService;
    private readonly ILogger<NotificationsApi> _logger;

    public NotificationsApi(NotificationSendingService notificationSendingService, ILogger<NotificationsApi> logger)
    {
        _notificationSendingService = notificationSendingService;
        _logger = logger;
    }

    public async Task SendAsync(NotificationRequest request)
    {
        try
        {
            await _notificationSendingService.SendAsync(ToDto(request));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Notification {Title} of type {Type} was not sent.", request.Title, request.Type);
        }
    }

    private static SendNotificationDto ToDto(NotificationRequest request)
    {
        return new SendNotificationDto(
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
                .ToList());
    }
}
