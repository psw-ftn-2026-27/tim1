using System.Net;
using FluentAssertions;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxCommandTests : BaseIntegrationTest
{
    public NotificationInboxCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Own_notification_marked_as_read_gets_its_read_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersClubInvitation.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(n => n.Id == notificationId).ReadAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Marking_as_read_deletes_own_notifications_read_more_than_seven_days_ago()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.ExplorersClubInvitation.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Any(n => n.Id == NotificationSeed.ExplorersLongReadAnnouncement.Id).Should().BeFalse();
        assertContext.Notifications.Any(n => n.Id == NotificationSeed.ExplorersReadAnnouncement.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Notification_of_another_user_cannot_be_marked_as_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.SecondExplorersFollowRequest.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(n => n.Id == notificationId).ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_a_notification_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/notifications/{NotificationSeed.ExplorersClubInvitation.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Marking_all_as_read_reads_every_own_notification_and_no_one_elses()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer && n.ReadAt == null)
            .Should().Be(0);
        assertContext.Notifications.Single(n => n.Id == NotificationSeed.SecondExplorersFollowRequest.Id)
            .ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_mark_all_notifications_as_read()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/notifications/read-all", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Chosen_action_is_carried_out_by_the_module_of_the_type_and_the_notification_is_resolved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersFollowRequest.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/actions/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.HandledActions.Actions.Should().Equal(
            new HandledAction(WellKnownUsers.Explorer, "accept", NotificationSeed.FollowRequestId));
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        var notification = assertContext.Notifications.Single(n => n.Id == notificationId);
        notification.ResolvedActionKey.Should().Be("accept");
        notification.ReadAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Action_refused_by_the_module_of_the_type_leaves_the_notification_unresolved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersWithdrawnFollowRequest.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/actions/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        var notification = assertContext.Notifications.Single(n => n.Id == notificationId);
        notification.ResolvedActionKey.Should().BeNull();
        notification.ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Action_of_a_type_no_module_carries_out_is_refused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersChallengeInvitation.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/actions/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(n => n.Id == notificationId).ResolvedActionKey.Should().BeNull();
    }

    [Fact]
    public async Task Action_the_notification_does_not_offer_is_refused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersFollowRequest.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/actions/ignore", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Factory.HandledActions.Actions.Should().BeEmpty();
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(n => n.Id == notificationId).ResolvedActionKey.Should().BeNull();
    }

    [Fact]
    public async Task Action_on_a_notification_of_another_user_is_refused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.SecondExplorersFollowRequest.Id;

        var response = await client.PostAsync($"/api/notifications/{notificationId}/actions/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        Factory.HandledActions.Actions.Should().BeEmpty();
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Single(n => n.Id == notificationId).ResolvedActionKey.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_choose_an_action()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/notifications/{NotificationSeed.ExplorersFollowRequest.Id}/actions/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Own_notification_deleted_is_gone()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.ExplorersReadAnnouncement.Id;
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.Notifications.Count();

        var response = await client.DeleteAsync($"/api/notifications/{notificationId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(countBefore - 1);
        assertContext.Notifications.Any(n => n.Id == notificationId).Should().BeFalse();
    }

    [Fact]
    public async Task Notification_of_another_user_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var notificationId = NotificationSeed.SecondExplorersFollowRequest.Id;

        var response = await client.DeleteAsync($"/api/notifications/{notificationId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Any(n => n.Id == notificationId).Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_notification()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/notifications/{NotificationSeed.ExplorersReadAnnouncement.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
