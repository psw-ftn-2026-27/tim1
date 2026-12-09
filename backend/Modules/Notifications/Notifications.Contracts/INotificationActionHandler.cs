namespace Notifications.Contracts;

/// <summary>
/// Carries out an action a user picked on a notification. The module that owns the type
/// implements it in its Application layer and registers it in its Add&lt;Name&gt;Module;
/// Notifications finds it by <see cref="Type"/>. Throwing (a DomainException with a message
/// for the user) refuses the action, and the notification stays unresolved.
/// </summary>
public interface INotificationActionHandler
{
    NotificationType Type { get; }

    Task HandleAsync(Guid userId, string actionKey, Guid referenceId);
}
