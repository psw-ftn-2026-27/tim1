using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ProfileViewing;
using Social.Domain.FollowRequests;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ProfileViewing;

public class ProfileViewingQueryTests : BaseIntegrationTest
{
    public ProfileViewingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Signed_in_user_sees_the_edited_profile_of_an_explorer()
    {
        var client = Factory.CreateClientFor(DemoUsers.Administrator, "administrator");
        var seeded = UserProfileSeed.DemoExplorerWithPicture;

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.Explorer}", JsonOptions);

        profile!.DisplayName.Should().NotBeNullOrEmpty();
        profile.FirstName.Should().Be(seeded.Name!.FirstName);
        profile.LastName.Should().Be(seeded.Name.LastName);
        profile.Biography.Should().Be(seeded.Biography);
        profile.PictureId.Should().Be(seeded.PictureId);
        profile.FollowerCount.Should().Be(FollowRequestSeed.All.Count(request =>
            request.RecipientId == DemoUsers.Explorer && request.Status == FollowRequestStatus.Accepted));
        profile.FollowingCount.Should().Be(FollowRequestSeed.All.Count(request =>
            request.SenderId == DemoUsers.Explorer && request.Status == FollowRequestStatus.Accepted));
    }

    [Fact]
    public async Task Unedited_profile_shows_the_username_without_a_picture_and_a_biography()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.SecondExplorer}", JsonOptions);

        profile!.DisplayName.Should().NotBeNullOrEmpty();
        profile.FirstName.Should().BeNull();
        profile.LastName.Should().BeNull();
        profile.Biography.Should().BeEmpty();
        profile.PictureId.Should().BeNull();
    }

    [Fact]
    public async Task Administrator_has_no_profile()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{DemoUsers.Administrator}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Visitor_whose_request_was_rejected_does_not_follow_the_owner()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.ThirdExplorer}", JsonOptions);

        profile!.Relation.Should().Be(FollowRelation.None);
        profile.FollowRequestId.Should().BeNull();
    }

    [Fact]
    public async Task Visitor_sees_that_the_owner_follows_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.ThirdExplorer}", JsonOptions);

        profile!.Relation.Should().Be(FollowRelation.FollowsVisitor);
        profile.FollowRequestId.Should().BeNull();
    }

    [Fact]
    public async Task Visitor_with_a_pending_request_sees_it_even_when_the_owner_follows_them()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.ThirdExplorer}", JsonOptions);

        profile!.Relation.Should().Be(FollowRelation.Requested);
        profile.FollowRequestId.Should().Be(FollowRequestSeed.DemoExplorerPendingToThirdExplorer.Id);
    }

    [Fact]
    public async Task Visitor_sees_that_they_follow_the_owner()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var profile = await client.GetFromJsonAsync<ProfileDto>($"/api/social/profiles/{DemoUsers.SecondExplorer}", JsonOptions);

        profile!.Relation.Should().Be(FollowRelation.Following);
        profile.FollowRequestId.Should().Be(FollowRequestSeed.DemoExplorerAcceptedToSecondExplorer.Id);
    }

    [Fact]
    public async Task Signed_in_user_sees_the_picture_of_an_explorer()
    {
        var client = Factory.CreateClientFor(DemoUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/social/profiles/{DemoUsers.Explorer}/picture");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(SocialApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task User_without_a_picture_gets_an_empty_answer()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{DemoUsers.SecondExplorer}/picture");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_profile()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/social/profiles/{DemoUsers.Explorer}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_picture()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/social/profiles/{DemoUsers.Explorer}/picture");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
