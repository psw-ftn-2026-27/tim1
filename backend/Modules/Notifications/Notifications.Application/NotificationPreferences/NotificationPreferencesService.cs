using Notifications.Domain.NotificationPreferences;

namespace Notifications.Application.NotificationPreferences;

public sealed class NotificationPreferencesService
{
    private readonly INotificationPreferenceRepository _notificationPreferenceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationPreferencesService(
        INotificationPreferenceRepository notificationPreferenceRepository,
        IUnitOfWork unitOfWork)
    {
        _notificationPreferenceRepository = notificationPreferenceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task SetTypeEnabledAsync(Guid userId, SetTypeEnabledDto dto)
    {
        var preference = await _notificationPreferenceRepository.GetByUserIdAsync(userId);
        if (preference is null)
        {
            preference = new NotificationPreference(userId);
            _notificationPreferenceRepository.Add(preference);
        }

        if (dto.Enabled)
        {
            preference.Enable(dto.Type);
        }
        else
        {
            preference.Disable(dto.Type);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
