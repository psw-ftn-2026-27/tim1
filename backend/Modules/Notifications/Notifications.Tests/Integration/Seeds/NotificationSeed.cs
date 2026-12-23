using Notifications.Domain.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationSeed
{
    public static readonly Guid FollowRequestId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    public static readonly Guid SecondFollowRequestId = Guid.Parse("40000000-0000-0000-0000-000000000002");
    public static readonly Guid ChallengeId = Guid.Parse("40000000-0000-0000-0000-000000000003");

    public static readonly Notification ExplorersClubInvitation = new(
        WellKnownUsers.Explorer,
        NotificationType.Club,
        "Club invitation",
        "You are invited to join the Fortress walkers club.",
        "/social/clubs",
        NotificationPriority.Normal,
        null,
        null,
        [],
        DateTime.UtcNow.AddHours(-1));

    public static readonly Notification ExplorersUrgentPayment = new(
        WellKnownUsers.Explorer,
        NotificationType.Payment,
        "Top-up rejected",
        "Your wallet top-up was rejected.",
        "/payment/wallet",
        NotificationPriority.High,
        null,
        null,
        [],
        DateTime.UtcNow.AddHours(-2));

    /// <summary>Unread and grouped, so a new notification of the same group merges into it.</summary>
    public static readonly Notification ExplorersUnreadClubPosts = new(
        WellKnownUsers.Explorer,
        NotificationType.Club,
        "New post in Fortress walkers",
        "Ana posted in Fortress walkers.",
        "/social/clubs",
        NotificationPriority.Normal,
        "club-1-posts",
        null,
        [],
        DateTime.UtcNow.AddHours(-3));

    /// <summary>Read and grouped, so a new notification of the same group starts a new one.</summary>
    public static readonly Notification ExplorersReadClubPosts;

    public static readonly Notification ExplorersReadAnnouncement;

    /// <summary>Read more than seven days ago, so the list no longer shows it.</summary>
    public static readonly Notification ExplorersLongReadAnnouncement;

    /// <summary>Its actions are carried out by the test handler.</summary>
    public static readonly Notification ExplorersFollowRequest = new(
        WellKnownUsers.Explorer,
        NotificationType.Follow,
        "Follow request",
        "Ana wants to follow you.",
        "/social/follow-requests",
        NotificationPriority.Normal,
        null,
        FollowRequestId,
        [new NotificationAction("accept", "Accept"), new NotificationAction("reject", "Reject")],
        DateTime.UtcNow.AddHours(-5));

    /// <summary>The test handler refuses actions on it.</summary>
    public static readonly Notification ExplorersWithdrawnFollowRequest = new(
        WellKnownUsers.Explorer,
        NotificationType.Follow,
        "Follow request",
        "Marko wants to follow you.",
        "/social/follow-requests",
        NotificationPriority.Normal,
        null,
        TestFollowActionHandler.RefusedReferenceId,
        [new NotificationAction("accept", "Accept"), new NotificationAction("reject", "Reject")],
        DateTime.UtcNow.AddHours(-6));

    /// <summary>No module carries out actions of Challenge notifications in the tests.</summary>
    public static readonly Notification ExplorersChallengeInvitation = new(
        WellKnownUsers.Explorer,
        NotificationType.Challenge,
        "Challenge invitation",
        "Ana challenges you to a quiz.",
        null,
        NotificationPriority.Normal,
        null,
        ChallengeId,
        [new NotificationAction("join", "Join")],
        DateTime.UtcNow.AddHours(-7));

    public static readonly Notification SecondExplorersFollowRequest = new(
        WellKnownUsers.SecondExplorer,
        NotificationType.Follow,
        "Follow request",
        "Ana wants to follow you.",
        "/social/follow-requests",
        NotificationPriority.Normal,
        null,
        SecondFollowRequestId,
        [new NotificationAction("accept", "Accept"), new NotificationAction("reject", "Reject")],
        DateTime.UtcNow.AddHours(-1));

    static NotificationSeed()
    {
        ExplorersReadClubPosts = new Notification(
            WellKnownUsers.Explorer,
            NotificationType.Club,
            "New post in Danube rowers",
            "Marko posted in Danube rowers.",
            "/social/clubs",
            NotificationPriority.Normal,
            "club-2-posts",
            null,
            [],
            DateTime.UtcNow.AddDays(-2));
        ExplorersReadClubPosts.MarkAsRead(DateTime.UtcNow.AddDays(-1));

        ExplorersReadAnnouncement = new Notification(
            WellKnownUsers.Explorer,
            NotificationType.Announcement,
            "Maintenance tonight",
            "The platform is offline from 2 to 3 AM.",
            null,
            NotificationPriority.Normal,
            null,
            null,
            [],
            DateTime.UtcNow.AddDays(-3));
        ExplorersReadAnnouncement.MarkAsRead(DateTime.UtcNow.AddDays(-2));

        ExplorersLongReadAnnouncement = new Notification(
            WellKnownUsers.Explorer,
            NotificationType.Announcement,
            "New tours this month",
            "Twelve new tours were published in Novi Sad.",
            null,
            NotificationPriority.Normal,
            null,
            null,
            [],
            DateTime.UtcNow.AddDays(-9));
        ExplorersLongReadAnnouncement.MarkAsRead(DateTime.UtcNow.AddDays(-8));
    }

    public static Notification[] All =>
    [
        ExplorersClubInvitation, ExplorersUrgentPayment, ExplorersUnreadClubPosts, ExplorersReadClubPosts,
        ExplorersReadAnnouncement, ExplorersLongReadAnnouncement, ExplorersFollowRequest, ExplorersWithdrawnFollowRequest,
        ExplorersChallengeInvitation, SecondExplorersFollowRequest
    ];
}
