using Notifications.Domain.NotificationPreferences;
using Notifications.Domain.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

/// <summary>Only the second explorer changed a setting; the explorer has the preference of a new user.</summary>
internal static class NotificationPreferenceSeed
{
    public static readonly NotificationPreference SecondExplorerWithoutClubs;

    static NotificationPreferenceSeed()
    {
        SecondExplorerWithoutClubs = new NotificationPreference(WellKnownUsers.SecondExplorer);
        SecondExplorerWithoutClubs.Disable(NotificationType.Club);
    }

    public static NotificationPreference[] All => [SecondExplorerWithoutClubs];
}
