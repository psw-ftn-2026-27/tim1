using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Application.Postcards;
using Social.Application.PostcardViewing;
using Xunit;

namespace Social.Tests.Integration.PostcardViewing;

/// <summary>
/// The postcards and their photos belong to Games, so these tests also seed that module, with
/// the module's own seeds.
/// </summary>
public class PostcardViewingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/social/postcards";

    public PostcardViewingQueryTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<GamesDbContext>(
        [
            .. GamesSeed.All,
            PostcardSeed.PrivatePhoto,
            PostcardSeed.PostcardWithPhoto,
            PostcardSeed.ExplorersEarlierPostcard,
            PostcardSeed.ExplorersLatestPostcard,
            PostcardSeed.OtherExplorersPostcard
        ]);
        Factory.ReseedGamesImageFiles([PostcardSeed.PrivatePhoto]);
    }

    [Fact]
    public async Task User_sees_all_of_only_their_own_postcards_with_the_latest_completed_tour_first()
    {
        var latest = PostcardSeed.ExplorersLatestPostcard;
        var earlier = PostcardSeed.ExplorersEarlierPostcard;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var postcards = await client.GetFromJsonAsync<List<MyPostcardDto>>(Url, JsonOptions);

        postcards!.Select(postcard => postcard.Id).Should().Equal(latest.Id, earlier.Id);
        postcards![0].Should().Be(new MyPostcardDto(latest.Id, latest.SessionId, latest.TourId, latest.TourName,
            latest.CompletedAt, false, latest.Crop.HorizontalOffset, latest.Crop.VerticalOffset, latest.Crop.Zoom,
            latest.Message.Text, PostcardFrame.Copper));
    }

    [Fact]
    public async Task User_sees_the_photo_of_their_own_postcard()
    {
        var client = Factory.CreateClientFor(PostcardSeed.PhotoOwner, "explorer");

        var response = await client.GetAsync($"{Url}/{PostcardSeed.PostcardWithPhoto.Id}/photo");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(SocialApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task User_cannot_see_the_photo_of_someone_elses_postcard()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PostcardSeed.PostcardWithPhoto.Id}/photo");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_the_album()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_who_is_not_an_explorer_cannot_open_the_album()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
