using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.NotificationCleanup;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Xunit;

namespace Notifications.Tests.Integration.NotificationCleanup;

public class NotificationCleanupCommandTests : BaseIntegrationTest
{
    public NotificationCleanupCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Cleanup_deletes_notifications_read_more_than_seven_days_ago_and_keeps_the_rest()
    {
        using var scope = Factory.Services.CreateScope();
        var cleanup = scope.ServiceProvider.GetRequiredService<NotificationCleanupService>();

        await cleanup.RemoveLongReadAsync();

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Any(n => n.Id == NotificationSeed.ExplorersLongReadAnnouncement.Id).Should().BeFalse();
        assertContext.Notifications.Any(n => n.Id == NotificationSeed.ExplorersReadAnnouncement.Id).Should().BeTrue();
        assertContext.Notifications.Any(n => n.Id == NotificationSeed.ExplorersClubInvitation.Id).Should().BeTrue();
    }
}
