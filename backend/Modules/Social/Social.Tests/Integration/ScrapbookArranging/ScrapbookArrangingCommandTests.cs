using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Application.Scrapbooks;
using Social.Domain.Scrapbooks;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ScrapbookArranging;

/// <summary>The postcards belong to Games, so these tests also seed that module, with the module's own seeds.</summary>
public class ScrapbookArrangingCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/social/scrapbook";

    public ScrapbookArrangingCommandTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<GamesDbContext>(
        [
            .. GamesSeed.All,
            PostcardSeed.ExplorersEarlierPostcard,
            PostcardSeed.ExplorersLatestPostcard,
            PostcardSeed.OtherExplorersPostcard
        ]);
    }

    [Fact]
    public async Task First_save_creates_the_scrapbook()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var request = new ScrapbookDto(
            [new ScrapbookPostcardDto(PostcardSeed.OtherExplorersPostcard.Id, new PlacementDto(3, 25.5, 60, -4, 1))],
            [new ScrapbookNoteDto("Zalazak sunca", NoteColor.Blue, new PlacementDto(3, 70, 30, 2, 2))],
            [new ScrapbookStickerDto(StickerKind.Plane, new PlacementDto(4, 10, 90, 15, 1))]);
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var scrapbookCountBefore = arrangeContext.Scrapbooks.Count();

        var response = await client.PutAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Scrapbooks.Count().Should().Be(scrapbookCountBefore + 1);
        var stored = assertContext.Scrapbooks.Single(scrapbook => scrapbook.UserId == WellKnownUsers.SecondExplorer);
        stored.Postcards.Should().Equal(
            new ScrapbookPostcard(PostcardSeed.OtherExplorersPostcard.Id, new Placement(3, 25.5, 60, -4, 1)));
        stored.Notes.Should().Equal(new ScrapbookNote("Zalazak sunca", NoteColor.Blue, new Placement(3, 70, 30, 2, 2)));
        stored.Stickers.Should().Equal(new ScrapbookSticker(StickerKind.Plane, new Placement(4, 10, 90, 15, 1)));
    }

    [Fact]
    public async Task Next_save_replaces_the_whole_content_of_the_same_scrapbook()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new ScrapbookDto(
            [new ScrapbookPostcardDto(PostcardSeed.ExplorersEarlierPostcard.Id, new PlacementDto(5, 50, 50, 0, 1))],
            [],
            [
                new ScrapbookStickerDto(StickerKind.Compass, new PlacementDto(5, 20, 20, 0, 2)),
                new ScrapbookStickerDto(StickerKind.Mountain, new PlacementDto(6, 80, 80, 0, 1))
            ]);

        var response = await client.PutAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Scrapbooks.Single(scrapbook => scrapbook.UserId == WellKnownUsers.Explorer);
        stored.Id.Should().Be(ScrapbookSeed.ExplorersWithLatestPostcard.Id);
        stored.Postcards.Should().Equal(
            new ScrapbookPostcard(PostcardSeed.ExplorersEarlierPostcard.Id, new Placement(5, 50, 50, 0, 1)));
        stored.Notes.Should().BeEmpty();
        stored.Stickers.Should().Equal(
            new ScrapbookSticker(StickerKind.Compass, new Placement(5, 20, 20, 0, 2)),
            new ScrapbookSticker(StickerKind.Mountain, new Placement(6, 80, 80, 0, 1)));
    }

    [Fact]
    public async Task Scrapbook_with_someone_elses_postcard_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var previous = ScrapbookSeed.ExplorersWithLatestPostcard;
        var request = new ScrapbookDto(
            [new ScrapbookPostcardDto(PostcardSeed.OtherExplorersPostcard.Id, new PlacementDto(1, 50, 50, 0, 1))], [], []);

        var response = await client.PutAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Scrapbooks.Single(scrapbook => scrapbook.UserId == WellKnownUsers.Explorer);
        stored.Postcards.Should().Equal(previous.Postcards);
        stored.Notes.Should().Equal(previous.Notes);
        stored.Stickers.Should().Equal(previous.Stickers);
    }

    [Fact]
    public async Task Anonymous_user_cannot_save_a_scrapbook()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(Url, new ScrapbookDto([], [], []), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_who_is_not_an_explorer_cannot_save_a_scrapbook()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(Url, new ScrapbookDto([], [], []), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
