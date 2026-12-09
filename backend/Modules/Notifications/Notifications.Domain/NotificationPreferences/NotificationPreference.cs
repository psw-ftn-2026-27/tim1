using Notifications.Domain.Notifications;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.NotificationPreferences;

/// <summary>
/// The notification types one user turned off. A user without a stored preference gets every
/// type. Payment is mandatory and cannot be turned off.
/// </summary>
public sealed class NotificationPreference : AggregateRoot
{
    public Guid UserId { get; private set; }
    public List<NotificationType> DisabledTypes { get; private set; }

    private NotificationPreference()
    {
        DisabledTypes = null!;
    }

    public NotificationPreference(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
        DisabledTypes = [];
    }

    public static bool IsMandatory(NotificationType type) => type == NotificationType.Payment;

    public void Disable(NotificationType type)
    {
        if (IsMandatory(type))
        {
            throw new DomainException($"Notifications of type {type} are mandatory.");
        }
        if (!DisabledTypes.Contains(type))
        {
            DisabledTypes.Add(type);
        }
    }

    public void Enable(NotificationType type)
    {
        DisabledTypes.Remove(type);
    }

    public bool IsEnabled(NotificationType type) => !DisabledTypes.Contains(type);
}
