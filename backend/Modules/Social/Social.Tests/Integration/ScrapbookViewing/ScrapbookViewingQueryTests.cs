using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Application.Postcards;
using Social.Application.Scrapbooks;
using Social.Application.ScrapbookViewing;
using Social.Domain.Scrapbooks;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ScrapbookViewing;

/// <summary>
/// The postcards and their photos belong to Games, so these tests also seed that module, with
/// the module's own seeds. The visitor is an administrator, because every signed-in user may look.
/// </summary>
public class ScrapbookViewingQueryTests : BaseIntegrationTest
{
    public ScrapbookViewingQueryTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<GamesDbContext>(
        [
            .. GamesSeed.All,
            PostcardSeed.PrivatePhoto,
            PostcardSeed.PostcardWithPhoto,
            PostcardSeed.ExplorersEarlierPostcard,
            PostcardSeed.ExplorersLatestPostcard
        ]);
        Factory.ReseedGamesImageFiles([PostcardSeed.PrivatePhoto]);
    }

    [Fact]
    public async Task Visitor_sees_the_saved_layout()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var scrapbook = await client.GetFromJsonAsync<ScrapbookDto>(Url(WellKnownUsers.Explorer), JsonOptions);

        scrapbook!.Postcards.Should().Equal(
            new ScrapbookPostcardDto(PostcardSeed.ExplorersLatestPostcard.Id, new PlacementDto(1, 30, 40, -5, 1)));
        scrapbook.Notes.Should().Equal(
            new ScrapbookNoteDto("Najlepši vidikovac", NoteColor.Pink, new PlacementDto(1, 70, 20, 3.5, 2)));
        scrapbook.Stickers.Should().Equal(
            new ScrapbookStickerDto(StickerKind.Tent, new PlacementDto(8, 50, 50, 0, 1)));
    }

    [Fact]
    public async Task Scrapbook_that_was_never_saved_is_empty()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var scrapbook = await client.GetFromJsonAsync<ScrapbookDto>(Url(WellKnownUsers.SecondExplorer), JsonOptions);

        scrapbook.Should().BeEquivalentTo(new ScrapbookDto([], [], []));
    }

    [Fact]
    public async Task Visitor_sees_only_the_postcards_from_the_scrapbook_and_never_their_sessions()
    {
        var postcard = PostcardSeed.ExplorersLatestPostcard;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var body = await client.GetStringAsync($"{Url(WellKnownUsers.Explorer)}/postcards");

        JsonSerializer.Deserialize<List<VisiblePostcardDto>>(body, JsonOptions).Should().Equal(
            new VisiblePostcardDto(postcard.Id, postcard.TourId, postcard.TourName, postcard.CompletedAt, false,
                postcard.Crop.HorizontalOffset, postcard.Crop.VerticalOffset, postcard.Crop.Zoom,
                postcard.Message.Text, PostcardFrame.Copper));
        body.Should().NotContain(postcard.SessionId.ToString());
    }

    [Fact]
    public async Task Visitor_sees_the_photo_of_a_postcard_in_the_scrapbook_and_the_browser_does_not_keep_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(PhotoUrl());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(SocialApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task Visitor_no_longer_sees_the_photo_of_a_postcard_taken_out_of_the_scrapbook()
    {
        Factory.Reseed<SocialDbContext>([ScrapbookSeed.PhotoOwnersAfterPhotoRemoval]);
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(PhotoUrl());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/postcards")]
    public async Task Anonymous_user_cannot_see_a_scrapbook(string path)
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url(WellKnownUsers.Explorer) + path);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string Url(Guid userId) => $"/api/social/profiles/{userId}/scrapbook";

    private static string PhotoUrl()
    {
        return $"{Url(PostcardSeed.PhotoOwner)}/postcards/{PostcardSeed.PostcardWithPhoto.Id}/photo";
    }
}
