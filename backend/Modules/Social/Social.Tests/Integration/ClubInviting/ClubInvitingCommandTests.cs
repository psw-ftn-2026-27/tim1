using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Shared.Tests;
using Social.Domain.Clubs;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubInviting;

public class ClubInvitingCommandTests : BaseIntegrationTest
{
    public ClubInvitingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_sends_an_invitation_that_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var clubId = ClubSeed.HikersClub.Id;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var invitationCountBefore = arrangeContext.Clubs.Single(club => club.Id == clubId).Invitations.Count;

        var response = await client.PostAsync($"/api/social/clubs/{clubId}/invitations/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Clubs.Single(club => club.Id == clubId);
        stored.Invitations.Should().HaveCount(invitationCountBefore + 1);
        stored.Invitations.Should().Contain(invitation => invitation.UserId == WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_send_an_invitation()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/social/clubs/{ClubSeed.HikersClub.Id}/invitations/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_send_an_invitation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(
            $"/api/social/clubs/{ClubSeed.HikersClub.Id}/invitations/{WellKnownUsers.SecondExplorer}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Invited_user_accepts_and_becomes_a_member_without_a_pending_invitation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var clubId = ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id;

        var response = await client.PutAsync($"/api/social/clubs/{clubId}/invitations/mine/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Clubs.Single(club => club.Id == clubId);
        stored.Members.Should().ContainSingle(member => member.UserId == WellKnownUsers.SecondExplorer)
            .Which.Role.Should().Be(ClubRole.Member);
        stored.Invitations.Should().NotContain(invitation => invitation.UserId == WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Anonymous_user_cannot_accept_an_invitation()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync(
            $"/api/social/clubs/{ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id}/invitations/mine/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_accept_an_invitation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync(
            $"/api/social/clubs/{ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id}/invitations/mine/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_decline_an_invitation()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync(
            $"/api/social/clubs/{ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id}/invitations/mine/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_decline_an_invitation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync(
            $"/api/social/clubs/{ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id}/invitations/mine/decline", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Accept_from_the_notification_makes_the_invited_user_a_member()
    {
        var clubId = ClubSeed.SwimmersClubWithSecondExplorersPendingInvitation.Id;
        using var scope = Factory.Services.CreateScope();
        var handler = ClubHandler(scope);

        await handler.HandleAsync(WellKnownUsers.SecondExplorer, "accept", clubId);

        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var club = assertContext.Clubs.Single(c => c.Id == clubId);
        club.Members.Should().Contain(member => member.UserId == WellKnownUsers.SecondExplorer);
        club.Invitations.Should().NotContain(invitation => invitation.UserId == WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public async Task Notification_action_on_an_invitation_already_answered_on_the_social_page_is_done_without_change()
    {
        var clubId = ClubSeed.HikersClub.Id;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var membersBefore = arrangeContext.Clubs.Single(c => c.Id == clubId).Members.Count;
        using var scope = Factory.Services.CreateScope();
        var handler = ClubHandler(scope);

        var accept = () => handler.HandleAsync(WellKnownUsers.SecondExplorer, "accept", clubId);

        await accept.Should().NotThrowAsync();
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Clubs.Single(c => c.Id == clubId).Members.Count.Should().Be(membersBefore);
    }

    private static INotificationActionHandler ClubHandler(IServiceScope scope)
    {
        return scope.ServiceProvider.GetServices<INotificationActionHandler>()
            .Single(handler => handler.Type == NotificationType.Club);
    }
}
