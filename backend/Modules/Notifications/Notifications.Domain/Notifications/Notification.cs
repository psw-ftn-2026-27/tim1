using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.Notifications;

/// <summary>
/// One message to one user. Notifications with the same group key merge while unread, so the
/// user sees one notification with a count instead of many alike. A notification with actions
/// waits until the user picks one; the module that owns the type carries the action out.
/// </summary>
public sealed class Notification : AggregateRoot
{
    public const int MaxTitleLength = 100;
    public const int MaxTextLength = 500;
    public const int MaxActions = 2;

    /// <summary>How long a read notification stays visible before it goes away.</summary>
    public static readonly TimeSpan KeptAfterRead = TimeSpan.FromDays(7);

    private readonly List<NotificationAction> _actions = [];

    public Guid RecipientId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; }
    public string Text { get; private set; }
    public string? Link { get; private set; }
    public NotificationPriority Priority { get; private set; }
    public string? GroupKey { get; private set; }
    public int Count { get; private set; }
    public Guid? ReferenceId { get; private set; }
    public IReadOnlyList<NotificationAction> Actions => _actions;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public string? ResolvedActionKey { get; private set; }

    private Notification()
    {
        Title = null!;
        Text = null!;
    }

    public Notification(
        Guid recipientId,
        NotificationType type,
        string title,
        string text,
        string? link,
        NotificationPriority priority,
        string? groupKey,
        Guid? referenceId,
        List<NotificationAction> actions,
        DateTime now)
        : base(Guid.NewGuid())
    {
        EnsureContent(title, text);
        EnsureLink(link);
        EnsureActions(actions, referenceId, groupKey);

        RecipientId = recipientId;
        Type = type;
        Title = title;
        Text = text;
        Link = link;
        Priority = priority;
        GroupKey = groupKey;
        ReferenceId = referenceId;
        _actions.AddRange(actions);
        Count = 1;
        CreatedAt = now;
    }

    private static void EnsureLink(string? link)
    {
        if (link is not null && !link.StartsWith('/'))
        {
            throw new DomainException("A notification link is a frontend route and starts with /.");
        }
    }

    // P4 and P5: at most two actions with different keys, tied to a referenced thing, never grouped.
    private static void EnsureActions(List<NotificationAction> actions, Guid? referenceId, string? groupKey)
    {
        if (actions.Count > MaxActions)
        {
            throw new DomainException($"A notification has at most {MaxActions} actions.");
        }
        if (actions.Select(action => action.Key).Distinct().Count() != actions.Count)
        {
            throw new DomainException("The actions of a notification have different keys.");
        }
        if (actions.Count > 0 && referenceId is null)
        {
            throw new DomainException("A notification with actions requires the ID of the thing they act on.");
        }
        if (actions.Count > 0 && groupKey is not null)
        {
            throw new DomainException("A notification with actions cannot be grouped.");
        }
    }

    /// <summary>A request to send a notification names at least one recipient.</summary>
    public static void EnsureRecipients(IReadOnlyCollection<Guid> recipientIds)
    {
        if (recipientIds.Count == 0)
        {
            throw new DomainException("A notification requires at least one recipient.");
        }
    }

    /// <summary>Merges a newer notification of the same group into this one, which the user has not read yet.</summary>
    public void Regroup(string title, string text, NotificationPriority priority, DateTime now)
    {
        if (GroupKey is null)
        {
            throw new DomainException("Only a grouped notification takes in another one.");
        }
        if (ReadAt is not null)
        {
            throw new DomainException("A read notification takes in no other one.");
        }
        EnsureContent(title, text);

        Title = title;
        Text = text;
        // An unread High notification stays High: a normal one merged into it does not hide it.
        if (Priority != NotificationPriority.High)
        {
            Priority = priority;
        }
        Count++;
        CreatedAt = now;
    }

    /// <summary>Reading again keeps the first moment, because the cleanup counts from it.</summary>
    public void MarkAsRead(DateTime now)
    {
        ReadAt ??= now;
    }

    public void Resolve(string key, DateTime now)
    {
        if (_actions.Count == 0)
        {
            throw new DomainException("The notification has no actions.");
        }
        if (ResolvedActionKey is not null)
        {
            throw new DomainException("An action of the notification was already chosen.");
        }
        if (_actions.All(action => action.Key != key))
        {
            throw new DomainException($"The notification has no action {key}.");
        }

        ResolvedActionKey = key;
        MarkAsRead(now);
    }

    private static void EnsureContent(string title, string text)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > MaxTitleLength)
        {
            throw new DomainException($"A notification requires a title of at most {MaxTitleLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength)
        {
            throw new DomainException($"A notification requires a text of at most {MaxTextLength} characters.");
        }
    }
}
