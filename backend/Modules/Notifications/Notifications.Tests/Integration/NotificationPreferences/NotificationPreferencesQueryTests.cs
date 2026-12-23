using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Application.NotificationPreferences;
using Notifications.Domain.Notifications;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationPreferences;

public class NotificationPreferencesQueryTests : BaseIntegrationTest
{
    public NotificationPreferencesQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_who_never_changed_a_setting_gets_every_type_with_payment_mandatory()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var preferences = await client.GetFromJsonAsync<List<NotificationTypePreferenceDto>>(
            "/api/notifications/preferences", JsonOptions);

        preferences!.Select(preference => preference.Type).Should().BeEquivalentTo(Enum.GetValues<NotificationType>());
        preferences.Should().OnlyContain(preference => preference.Enabled);
        preferences.Where(preference => preference.Mandatory).Select(preference => preference.Type)
            .Should().Equal(NotificationType.Payment);
    }

    [Fact]
    public async Task Type_the_user_turned_off_shows_as_disabled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var preferences = await client.GetFromJsonAsync<List<NotificationTypePreferenceDto>>(
            "/api/notifications/preferences", JsonOptions);

        preferences!.Where(preference => !preference.Enabled).Select(preference => preference.Type)
            .Should().Equal(NotificationPreferenceSeed.SecondExplorerWithoutClubs.DisabledTypes);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_settings()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/notifications/preferences");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
