using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationCleanup;

public sealed class NotificationCleanupService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationCleanupService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Deletes every user's notifications read longer ago than Notification.KeptAfterRead.
    /// The list already hides them; this removes them from the database as well.
    /// </summary>
    public async Task RemoveLongReadAsync()
    {
        var longRead = await _notificationRepository.GetReadBeforeAsync(DateTime.UtcNow - Notification.KeptAfterRead);
        foreach (var notification in longRead)
        {
            _notificationRepository.Remove(notification);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
