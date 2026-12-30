using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.Postcards;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.Postcards;

public class PostcardQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/postcards";

    public PostcardQueryTests(GamesApiFactory factory) : base(factory,
        PostcardSeed.ExplorersEarlierPostcard, PostcardSeed.ExplorersLatestPostcard, PostcardSeed.OtherExplorersPostcard) { }

    [Fact]
    public async Task An_album_shows_the_owners_latest_postcards_first()
    {
        using var owner = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = new[] { PostcardSeed.ExplorersLatestPostcard, PostcardSeed.ExplorersEarlierPostcard };

        var album = await owner.GetFromJsonAsync<PageResult<PostcardDto>>($"{Url}?pageSize=1", JsonOptions);

        album!.TotalCount.Should().Be(expected.Length);
        album.Items.Should().ContainSingle(postcard => postcard.Id == expected[0].Id)
            .Which.FrameDesign.Should().Be(expected[0].FrameDesign);
    }

    [Fact]
    public async Task The_owner_can_open_the_saved_design()
    {
        var saved = PostcardSeed.ExplorersLatestPostcard;
        using var owner = Factory.CreateClientFor(saved.OwnerId, "explorer");

        var postcard = await owner.GetFromJsonAsync<PostcardDto>($"{Url}/{saved.SessionId}", JsonOptions);

        postcard.Should().Be(new PostcardDto(saved.Id, saved.SessionId, saved.TourId, saved.TourName,
            saved.CompletedAt, saved.PhotoId, saved.Crop.HorizontalOffset, saved.Crop.VerticalOffset,
            saved.Crop.Zoom, saved.Message.Text, saved.FrameDesign));
    }

    [Fact]
    public async Task Another_explorer_cannot_open_a_saved_postcard()
    {
        var saved = PostcardSeed.ExplorersLatestPostcard;
        using var other = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        using var response = await other.GetAsync($"{Url}/{saved.SessionId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
