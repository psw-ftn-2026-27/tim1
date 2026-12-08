namespace Notifications.Application.Notifications;

/// <summary>What the bell shows: how many notifications are unread and whether one of them is High.</summary>
public sealed record UnreadSummaryDto(
    int Count,
    bool HasHigh);
