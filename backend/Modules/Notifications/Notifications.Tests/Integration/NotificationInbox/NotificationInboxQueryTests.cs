using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationInbox;

public class NotificationInboxQueryTests : BaseIntegrationTest
{
    public NotificationInboxQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_sees_their_own_notifications_newest_first_and_not_those_of_others()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<NotificationDto>>("/api/notifications?pageSize=100", JsonOptions);

        var expected = NotificationSeed.All
            .Where(notification => notification.RecipientId == WellKnownUsers.Explorer)
            .Where(notification => notification.Id != NotificationSeed.ExplorersLongReadAnnouncement.Id)
            .OrderByDescending(notification => notification.CreatedAt)
            .Select(notification => notification.Id);
        page!.Items.Select(notification => notification.Id).Should().Equal(expected);
        page.Items.Should().NotContain(notification => notification.Id == NotificationSeed.SecondExplorersFollowRequest.Id);
    }

    [Fact]
    public async Task Unread_only_shows_the_notifications_not_yet_read()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<NotificationDto>>(
            "/api/notifications?unreadOnly=true&pageSize=100", JsonOptions);

        var expected = NotificationSeed.All
            .Where(notification => notification.RecipientId == WellKnownUsers.Explorer && notification.ReadAt is null)
            .Select(notification => notification.Id);
        page!.Items.Select(notification => notification.Id).Should().BeEquivalentTo(expected);
        page.TotalCount.Should().Be(expected.Count());
    }

    [Fact]
    public async Task Notification_read_more_than_seven_days_ago_is_no_longer_shown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<NotificationDto>>("/api/notifications?pageSize=100", JsonOptions);

        page!.Items.Select(notification => notification.Id).Should()
            .NotContain(NotificationSeed.ExplorersLongReadAnnouncement.Id)
            .And.Contain(NotificationSeed.ExplorersReadAnnouncement.Id);
    }

    [Fact]
    public async Task Notification_with_actions_shows_its_buttons()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<NotificationDto>>("/api/notifications?pageSize=100", JsonOptions);

        var followRequest = page!.Items.Single(notification => notification.Id == NotificationSeed.ExplorersFollowRequest.Id);
        followRequest.Actions.Select(action => action.Key).Should().Equal("accept", "reject");
        followRequest.ResolvedActionKey.Should().BeNull();
    }

    [Fact]
    public async Task Unread_summary_counts_the_unread_notifications_and_tells_whether_one_is_urgent()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var summary = await client.GetFromJsonAsync<UnreadSummaryDto>("/api/notifications/unread-summary", JsonOptions);

        var unread = NotificationSeed.All
            .Where(notification => notification.RecipientId == WellKnownUsers.Explorer && notification.ReadAt is null)
            .ToList();
        summary!.Count.Should().Be(unread.Count);
        summary.HasHigh.Should().Be(unread.Any(notification => notification.Priority == NotificationPriority.High));
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_notifications()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/notifications");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_unread_summary()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/notifications/unread-summary");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
