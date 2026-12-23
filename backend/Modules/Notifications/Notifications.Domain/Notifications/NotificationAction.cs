using Shared.Domain.Exceptions;

namespace Notifications.Domain.Notifications;

/// <summary>A button on a notification: the key the owning module receives and the label the user sees.</summary>
public sealed record NotificationAction
{
    public string Key { get; private init; }
    public string Label { get; private init; }

    private NotificationAction()
    {
        Key = null!;
        Label = null!;
    }

    public NotificationAction(string key, string label)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new DomainException("A notification action requires a key.");
        }
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new DomainException("A notification action requires a label.");
        }

        Key = key;
        Label = label;
    }
}
