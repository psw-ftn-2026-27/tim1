namespace Notifications.Contracts;

/// <summary>
/// A button on a notification. Key is what the module's <see cref="INotificationActionHandler"/>
/// receives when the user clicks it, Label is the text on the button.
/// </summary>
public sealed record NotificationActionRequest(
    string Key,
    string Label);
