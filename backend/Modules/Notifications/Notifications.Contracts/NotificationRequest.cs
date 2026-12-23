namespace Notifications.Contracts;

/// <summary>
/// What a module asks Notifications to tell its users. Each recipient gets a notification of
/// their own. Link is a frontend route starting with "/", or none. A notification with the same
/// GroupKey as an unread one of the recipient is merged into it instead of being added. Actions
/// (at most two) need the ReferenceId of the thing they act on and cannot have a GroupKey.
/// </summary>
public sealed record NotificationRequest(
    List<Guid> RecipientIds,
    NotificationType Type,
    string Title,
    string Text,
    string? Link = null,
    NotificationPriority Priority = NotificationPriority.Normal,
    string? GroupKey = null,
    Guid? ReferenceId = null,
    List<NotificationActionRequest>? Actions = null);
