namespace Notifications.Contracts;

/// <summary>
/// The kinds of notifications the platform sends. A user turns kinds off in the settings, so
/// the list is closed: a new kind is a change of this contract, agreed with the platform team.
/// </summary>
public enum NotificationType
{
    Payment,
    Club,
    Announcement,
    Challenge,
    Follow,
    Partnership
}
