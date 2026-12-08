using Notifications.Application.Notifications;
using Notifications.Contracts;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;

namespace Notifications.Application.NotificationInbox;

/// <summary>
/// What a user does with their own notifications. Every change that moves the unread count
/// is announced to all of the user's open connections after the save.
/// </summary>
public sealed class NotificationInboxService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationReadRepository _notificationReadRepository;
    private readonly INotificationDelivery _notificationDelivery;
    private readonly IEnumerable<INotificationActionHandler> _actionHandlers;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationInboxService(
        INotificationRepository notificationRepository,
        INotificationReadRepository notificationReadRepository,
        INotificationDelivery notificationDelivery,
        IEnumerable<INotificationActionHandler> actionHandlers,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _notificationReadRepository = notificationReadRepository;
        _notificationDelivery = notificationDelivery;
        _actionHandlers = actionHandlers;
        _unitOfWork = unitOfWork;
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId)
    {
        var notification = await GetOwnNotificationAsync(userId, notificationId);

        var now = DateTime.UtcNow;
        notification.MarkAsRead(now);
        await RemoveLongReadAsync(userId, now);
        await _unitOfWork.SaveChangesAsync();

        await DeliverUnreadSummaryAsync(userId);
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var notifications = await _notificationRepository.GetUnreadOfRecipientAsync(userId);

        var now = DateTime.UtcNow;
        foreach (var notification in notifications)
        {
            notification.MarkAsRead(now);
        }
        await RemoveLongReadAsync(userId, now);
        await _unitOfWork.SaveChangesAsync();

        await DeliverUnreadSummaryAsync(userId);
    }

    /// <summary>
    /// The module that owns the notification's type carries the action out. If it refuses,
    /// the exception leaves before the save, so the notification stays unresolved.
    /// </summary>
    public async Task ResolveActionAsync(Guid userId, Guid notificationId, string key)
    {
        var notification = await GetOwnNotificationAsync(userId, notificationId);

        var now = DateTime.UtcNow;
        notification.Resolve(key, now);
        await RemoveLongReadAsync(userId, now);
        var type = ContractTypes.ToContract(notification.Type);
        var handler = _actionHandlers.FirstOrDefault(actionHandler => actionHandler.Type == type)
            ?? throw new DomainException($"No module carries out actions of {type} notifications.");
        await handler.HandleAsync(userId, key, notification.ReferenceId!.Value);
        await _unitOfWork.SaveChangesAsync();

        await DeliverUnreadSummaryAsync(userId);
    }

    public async Task DeleteAsync(Guid userId, Guid notificationId)
    {
        var notification = await GetOwnNotificationAsync(userId, notificationId);

        _notificationRepository.Remove(notification);
        await _unitOfWork.SaveChangesAsync();

        await DeliverUnreadSummaryAsync(userId);
    }

    private async Task<Notification> GetOwnNotificationAsync(Guid userId, Guid notificationId)
    {
        var notification = await _notificationRepository.GetByIdAsync(notificationId);
        if (notification is null || notification.RecipientId != userId)
        {
            throw new NotFoundException($"Notification {notificationId} does not exist.");
        }
        return notification;
    }

    // Every command that marks notifications as read also deletes the user's notifications
    // read longer ago than Notification.KeptAfterRead, which the list no longer shows.
    private async Task RemoveLongReadAsync(Guid userId, DateTime now)
    {
        var longRead = await _notificationRepository.GetReadBeforeAsync(userId, now - Notification.KeptAfterRead);
        foreach (var notification in longRead)
        {
            _notificationRepository.Remove(notification);
        }
    }

    private async Task DeliverUnreadSummaryAsync(Guid userId)
    {
        var summary = await _notificationReadRepository.GetUnreadSummaryAsync(userId);
        await _notificationDelivery.DeliverUnreadSummaryAsync(userId, summary);
    }
}
