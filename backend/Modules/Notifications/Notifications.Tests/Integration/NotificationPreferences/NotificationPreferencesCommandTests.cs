using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationPreferences;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationPreferences;

public class NotificationPreferencesCommandTests : BaseIntegrationTest
{
    public NotificationPreferencesCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Type_turned_off_by_a_user_who_never_changed_a_setting_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new SetTypeEnabledDto(NotificationType.Announcement, false);
        using var arrangeContext = Factory.CreateContext<NotificationsDbContext>();
        var countBefore = arrangeContext.NotificationPreferences.Count();

        var response = await client.PutAsJsonAsync("/api/notifications/preferences", dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences.Count().Should().Be(countBefore + 1);
        assertContext.NotificationPreferences.Single(p => p.UserId == WellKnownUsers.Explorer)
            .DisabledTypes.Should().Equal(NotificationType.Announcement);
    }

    [Fact]
    public async Task Type_turned_back_on_is_no_longer_disabled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var dto = new SetTypeEnabledDto(NotificationType.Club, true);

        var response = await client.PutAsJsonAsync("/api/notifications/preferences", dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences
            .Single(p => p.Id == NotificationPreferenceSeed.SecondExplorerWithoutClubs.Id)
            .DisabledTypes.Should().NotContain(NotificationType.Club);
    }

    [Fact]
    public async Task Payment_notifications_cannot_be_turned_off()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new SetTypeEnabledDto(NotificationType.Payment, false);

        var response = await client.PutAsJsonAsync("/api/notifications/preferences", dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.NotificationPreferences.Any(p => p.UserId == WellKnownUsers.Explorer).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_setting()
    {
        var client = Factory.CreateClient();
        var dto = new SetTypeEnabledDto(NotificationType.Club, false);

        var response = await client.PutAsJsonAsync("/api/notifications/preferences", dto, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
