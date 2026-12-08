using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration.NotificationLiveDelivery;

public class NotificationLiveDeliveryCommandTests : BaseIntegrationTest
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    public NotificationLiveDeliveryCommandTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Connected_user_receives_their_own_notification_and_no_one_else_does()
    {
        var request = new NotificationRequest(
            [WellKnownUsers.Explorer],
            NotificationType.Announcement,
            "New tours this week",
            "Five new tours were published.");
        await using var explorersConnection = await ConnectAsync(WellKnownUsers.Explorer, "explorer");
        await using var administratorsConnection = await ConnectAsync(WellKnownUsers.Administrator, "administrator");
        var explorerReceived = new TaskCompletionSource<bool>();
        var administratorReceived = new TaskCompletionSource<bool>();
        explorersConnection.On<object>("notificationReceived", _ => explorerReceived.TrySetResult(true));
        administratorsConnection.On<object>("notificationReceived", _ => administratorReceived.TrySetResult(true));
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();

        await notificationsApi.SendAsync(request);

        (await Task.WhenAny(explorerReceived.Task, Task.Delay(Wait))).Should().Be(explorerReceived.Task);
        (await Task.WhenAny(administratorReceived.Task, Task.Delay(TimeSpan.FromSeconds(1))))
            .Should().NotBe(administratorReceived.Task);
    }

    // Long polling runs over the test server's in-memory handler, which has no WebSockets.
    private async Task<HubConnection> ConnectAsync(Guid userId, string role)
    {
        var token = Factory.CreateAccessToken(userId, role);
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(Factory.Server.BaseAddress, "/hubs/notifications"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
        await connection.StartAsync();
        return connection;
    }
}
