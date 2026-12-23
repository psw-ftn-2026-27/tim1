using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationSending;

public class NotificationSendingCommandTests : BaseIntegrationTest
{
    public NotificationSendingCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Notification_sent_to_two_recipients_is_stored_once_for_each()
    {
        var request = new NotificationRequest(
            [WellKnownUsers.Explorer, WellKnownUsers.Administrator],
            NotificationType.Announcement,
            "New tours this week",
            "Five new tours were published.",
            "/exploration/tours");
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var explorersCountBefore = arrangeContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer);
        var administratorsCountBefore = arrangeContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Administrator);

        await notificationsApi.SendAsync(request);

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer)
            .Should().Be(explorersCountBefore + 1);
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Administrator)
            .Should().Be(administratorsCountBefore + 1);
        assertContext.Notifications
            .Where(n => n.Title == request.Title)
            .Select(n => n.RecipientId)
            .Should().BeEquivalentTo([WellKnownUsers.Explorer, WellKnownUsers.Administrator]);
    }

    [Fact]
    public async Task Recipient_who_turned_the_type_off_gets_no_notification()
    {
        var request = new NotificationRequest(
            [WellKnownUsers.SecondExplorer],
            NotificationType.Club,
            "Club invitation",
            "You are invited to join the Danube rowers club.");
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.SecondExplorer);

        await notificationsApi.SendAsync(request);

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.SecondExplorer)
            .Should().Be(countBefore);
    }

    [Fact]
    public async Task Notification_of_a_group_the_recipient_has_not_read_merges_into_it()
    {
        var request = new NotificationRequest(
            [WellKnownUsers.Explorer],
            NotificationType.Club,
            "New post in Fortress walkers",
            "Marko posted in Fortress walkers.",
            "/social/clubs",
            GroupKey: NotificationSeed.ExplorersUnreadClubPosts.GroupKey);
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer);

        await notificationsApi.SendAsync(request);

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer).Should().Be(countBefore);
        var group = assertContext.Notifications.Single(n => n.Id == NotificationSeed.ExplorersUnreadClubPosts.Id);
        group.Count.Should().Be(2);
        group.Text.Should().Be(request.Text);
        assertContext.Notifications
            .Count(n => n.RecipientId == WellKnownUsers.Explorer && n.GroupKey == request.GroupKey && n.ReadAt == null)
            .Should().Be(1);
    }

    [Fact]
    public async Task Notification_of_a_group_the_recipient_already_read_starts_a_new_one()
    {
        var request = new NotificationRequest(
            [WellKnownUsers.Explorer],
            NotificationType.Club,
            "New post in Danube rowers",
            "Ana posted in Danube rowers.",
            "/social/clubs",
            GroupKey: NotificationSeed.ExplorersReadClubPosts.GroupKey);
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer);

        await notificationsApi.SendAsync(request);

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(n => n.RecipientId == WellKnownUsers.Explorer).Should().Be(countBefore + 1);
        var newNotification = assertContext.Notifications.Single(n =>
            n.GroupKey == request.GroupKey && n.Id != NotificationSeed.ExplorersReadClubPosts.Id);
        newNotification.Count.Should().Be(1);
        newNotification.ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Send_that_fails_does_not_fail_the_sending_module()
    {
        var request = new NotificationRequest(
            [],
            NotificationType.Announcement,
            "New tours this week",
            "Five new tours were published.");
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.Notifications.Count();

        var send = () => notificationsApi.SendAsync(request);

        await send.Should().NotThrowAsync();
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count().Should().Be(countBefore);
    }
}
