namespace Notifications.Contracts;

/// <summary>
/// What Notifications offers the modules that need to tell a user something.
/// </summary>
public interface INotificationsApi
{
    /// <summary>
    /// Stores a notification for every recipient and delivers it live to those who are signed
    /// in. A recipient who turned the type off gets nothing; Payment cannot be turned off. Call
    /// it after your own data is saved: an error here does not undo your change. A request
    /// without recipients, or one that breaks a rule of <see cref="NotificationRequest"/>,
    /// stores nothing and reports an error to the caller.
    /// </summary>
    Task SendAsync(NotificationRequest request);
}
