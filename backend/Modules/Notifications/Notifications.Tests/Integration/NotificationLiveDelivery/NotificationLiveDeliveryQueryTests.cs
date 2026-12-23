using System.Net;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationLiveDelivery;

public class NotificationLiveDeliveryQueryTests : BaseIntegrationTest
{
    private const string HubNegotiate = "/hubs/notifications/negotiate?negotiateVersion=1";

    public NotificationLiveDeliveryQueryTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Browser_opens_the_hub_with_the_token_in_the_address()
    {
        var token = Factory.CreateAccessToken(WellKnownUsers.Explorer, "explorer");
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{HubNegotiate}&access_token={token}", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_the_hub()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(HubNegotiate, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_in_the_address_is_not_accepted_outside_the_hub()
    {
        var token = Factory.CreateAccessToken(WellKnownUsers.Explorer, "explorer");
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/notifications?access_token={token}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
