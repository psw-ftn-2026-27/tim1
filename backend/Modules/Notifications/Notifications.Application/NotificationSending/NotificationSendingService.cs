using AutoMapper;
using Notifications.Application.NotificationPreferences;
using Notifications.Application.Notifications;
using Notifications.Domain.NotificationPreferences;
using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSending;

public sealed class NotificationSendingService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationReadRepository _notificationReadRepository;
    private readonly INotificationPreferenceRepository _notificationPreferenceRepository;
    private readonly INotificationDelivery _notificationDelivery;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationSendingService(
        INotificationRepository notificationRepository,
        INotificationReadRepository notificationReadRepository,
        INotificationPreferenceRepository notificationPreferenceRepository,
        INotificationDelivery notificationDelivery,
        IMapper mapper,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _notificationReadRepository = notificationReadRepository;
        _notificationPreferenceRepository = notificationPreferenceRepository;
        _notificationDelivery = notificationDelivery;
        _mapper = mapper;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Every recipient gets the new notification merged into an unread one of the same group,
    /// or as a notification of its own; a recipient who turned the type off gets nothing.
    /// Live delivery comes after the save, so it only ever announces stored notifications.
    /// </summary>
    public async Task SendAsync(SendNotificationDto dto)
    {
        var recipientIds = dto.RecipientIds.Distinct().ToList();
        Notification.EnsureRecipients(recipientIds);
        var now = DateTime.UtcNow;

        var stored = new List<Notification>();
        foreach (var recipientId in recipientIds)
        {
            var notification = await StoreForRecipientAsync(recipientId, dto, now);
            if (notification is not null)
            {
                stored.Add(notification);
            }
        }
        await _unitOfWork.SaveChangesAsync();

        await DeliverAsync(stored);
    }

    // The new notification, the unread group it merged into, or nothing when the type is off.
    private async Task<Notification?> StoreForRecipientAsync(Guid recipientId, SendNotificationDto dto, DateTime now)
    {
        var actions = dto.Actions.Select(action => new NotificationAction(action.Key, action.Label)).ToList();
        var notification = new Notification(
            recipientId, dto.Type, dto.Title, dto.Text, dto.Link, dto.Priority,
            dto.GroupKey, dto.ReferenceId, actions, now);

        var preference = await _notificationPreferenceRepository.GetByUserIdAsync(recipientId)
            ?? new NotificationPreference(recipientId);
        if (!preference.IsEnabled(notification.Type))
        {
            return null;
        }

        var group = notification.GroupKey is null
            ? null
            : await _notificationRepository.GetUnreadInGroupAsync(recipientId, notification.GroupKey);
        if (group is null)
        {
            _notificationRepository.Add(notification);
            return notification;
        }
        group.Regroup(notification.Title, notification.Text, notification.Priority, now);
        return group;
    }

    private async Task DeliverAsync(List<Notification> stored)
    {
        foreach (var notification in stored)
        {
            await _notificationDelivery.DeliverNotificationAsync(
                notification.RecipientId, _mapper.Map<NotificationDto>(notification));
            await _notificationDelivery.DeliverUnreadSummaryAsync(
                notification.RecipientId, await _notificationReadRepository.GetUnreadSummaryAsync(notification.RecipientId));
        }
    }
}
