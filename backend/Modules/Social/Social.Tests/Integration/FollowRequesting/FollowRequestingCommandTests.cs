using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Infrastructure.Persistence;
using Shared.Tests;
using Social.Domain.FollowRequests;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.FollowRequesting;

public class FollowRequestingCommandTests : BaseIntegrationTest
{
    public FollowRequestingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sends_a_follow_request_that_is_stored_as_pending()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var requestCountBefore = arrangeContext.FollowRequests.Count();
        using var arrangeNotificationsContext = Factory.CreateContext<NotificationsDbContext>();
        var notificationCountBefore = arrangeNotificationsContext.Notifications
            .Count(notification => notification.RecipientId == WellKnownUsers.Administrator);

        var response = await client.PostAsync($"/api/social/follow-requests/{WellKnownUsers.Administrator}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Count().Should().Be(requestCountBefore + 1);
        var stored = assertContext.FollowRequests.Single(request =>
            request.SenderId == WellKnownUsers.Explorer && request.RecipientId == WellKnownUsers.Administrator);
        stored.Status.Should().Be(FollowRequestStatus.Pending);
        using var assertNotificationsContext = Factory.CreateContext<NotificationsDbContext>();
        assertNotificationsContext.Notifications
            .Count(notification => notification.RecipientId == WellKnownUsers.Administrator)
            .Should().Be(notificationCountBefore + 1);
        assertNotificationsContext.Notifications.Should().ContainSingle(notification =>
            notification.RecipientId == WellKnownUsers.Administrator && notification.ReferenceId == stored.Id);
    }

    [Fact]
    public async Task Explorer_cannot_send_a_second_request_while_the_first_is_pending()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var requestCountBefore = arrangeContext.FollowRequests.Count();

        var response = await client.PostAsync($"/api/social/follow-requests/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Count().Should().Be(requestCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_send_a_follow_request()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/social/follow-requests/{WellKnownUsers.Administrator}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_send_a_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/social/follow-requests/{WellKnownUsers.Explorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_deletes_their_pending_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var requestId = FollowRequestSeed.ExplorerPendingToSecondExplorer.Id;

        var response = await client.DeleteAsync($"/api/social/follow-requests/{requestId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Any(request => request.Id == requestId).Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_follow_request_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var requestCountBefore = arrangeContext.FollowRequests.Count();

        var response = await client.DeleteAsync($"/api/social/follow-requests/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Count().Should().Be(requestCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_follow_request()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/social/follow-requests/{FollowRequestSeed.ExplorerPendingToSecondExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/social/follow-requests/{FollowRequestSeed.AdministratorPendingToExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Recipient_accepts_a_follow_request_and_the_sender_follows_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var requestId = FollowRequestSeed.AdministratorPendingToExplorer.Id;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var requestsBackToSenderBefore = arrangeContext.FollowRequests.Count(request =>
            request.SenderId == WellKnownUsers.Explorer && request.RecipientId == WellKnownUsers.Administrator);

        var response = await client.PutAsync($"/api/social/follow-requests/{requestId}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(request => request.Id == requestId).Status.Should().Be(FollowRequestStatus.Accepted);
        assertContext.FollowRequests.Count(request =>
            request.SenderId == WellKnownUsers.Explorer && request.RecipientId == WellKnownUsers.Administrator)
            .Should().Be(requestsBackToSenderBefore);
    }

    [Fact]
    public async Task Recipient_rejects_a_follow_request_that_is_stored_as_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var requestId = FollowRequestSeed.AdministratorPendingToExplorer.Id;

        var response = await client.PutAsync($"/api/social/follow-requests/{requestId}/reject", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(request => request.Id == requestId).Status.Should().Be(FollowRequestStatus.Rejected);
    }

    [Fact]
    public async Task Recipient_cannot_respond_to_a_follow_request_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsync($"/api/social/follow-requests/{Guid.NewGuid()}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sender_cannot_accept_their_own_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var requestId = FollowRequestSeed.ExplorerPendingToSecondExplorer.Id;

        var response = await client.PutAsync($"/api/social/follow-requests/{requestId}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(request => request.Id == requestId).Status.Should().Be(FollowRequestStatus.Pending);
    }

    [Fact]
    public async Task Recipient_cannot_reject_a_follow_request_that_is_already_answered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var requestId = FollowRequestSeed.SecondExplorerRejectedToExplorer.Id;

        var response = await client.PutAsync($"/api/social/follow-requests/{requestId}/reject", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(request => request.Id == requestId).Status.Should().Be(FollowRequestStatus.Rejected);
    }

    [Fact]
    public async Task Anonymous_user_cannot_accept_a_follow_request()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync($"/api/social/follow-requests/{FollowRequestSeed.AdministratorPendingToExplorer.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_accept_a_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/social/follow-requests/{FollowRequestSeed.AdministratorPendingToExplorer.Id}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_reject_a_follow_request()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync($"/api/social/follow-requests/{FollowRequestSeed.AdministratorPendingToExplorer.Id}/reject", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_reject_a_follow_request()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/social/follow-requests/{FollowRequestSeed.AdministratorPendingToExplorer.Id}/reject", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Accept_from_the_notification_makes_the_sender_a_follower()
    {
        var requestId = FollowRequestSeed.AdministratorPendingToExplorer.Id;
        using var scope = Factory.Services.CreateScope();
        var handler = FollowHandler(scope);

        await handler.HandleAsync(WellKnownUsers.Explorer, "accept", requestId);

        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(r => r.Id == requestId).Status.Should().Be(FollowRequestStatus.Accepted);
    }

    [Fact]
    public async Task Notification_action_on_a_request_already_answered_on_the_social_page_is_done_without_change()
    {
        var requestId = FollowRequestSeed.SecondExplorerRejectedToExplorer.Id;
        using var scope = Factory.Services.CreateScope();
        var handler = FollowHandler(scope);

        var accept = () => handler.HandleAsync(WellKnownUsers.Explorer, "accept", requestId);

        await accept.Should().NotThrowAsync();
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.FollowRequests.Single(r => r.Id == requestId).Status.Should().Be(FollowRequestStatus.Rejected);
    }

    private static INotificationActionHandler FollowHandler(IServiceScope scope)
    {
        return scope.ServiceProvider.GetServices<INotificationActionHandler>()
            .Single(handler => handler.Type == NotificationType.Follow);
    }
}
