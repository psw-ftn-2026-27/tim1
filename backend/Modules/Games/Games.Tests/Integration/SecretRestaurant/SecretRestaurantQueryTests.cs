using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.SecretRestaurant;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using SkiaSharp;
using Xunit;

namespace Games.Tests.Integration.SecretRestaurant;

public sealed class SecretRestaurantQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/secret-restaurant";

    public SecretRestaurantQueryTests(GamesApiFactory factory) : base(factory, SecretRestaurantSeed.All) { }

    [Fact]
    public async Task Unfinished_round_shows_the_hints_but_not_the_secret()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = SecretRestaurantSeed.ExplorersRoundWithTwoMisses;

        var body = await client.GetFromJsonAsync<JsonElement>($"{Url}/today", JsonOptions);

        var today = body.Deserialize<SecretRestaurantDto>(JsonOptions)!;
        today.Places.Select(place => place.Id).Should().BeEquivalentTo(FoodPlaceSeed.All.Select(place => place.Id));
        today.Round!.Guesses.Select(guess => guess.FoodPlaceId)
            .Should().Equal(seeded.Guesses.Select(guess => guess.FoodPlaceId));
        today.Round.PhotoStep.Should().Be(seeded.Guesses.Count);
        today.Round.IsFinished.Should().BeFalse();
        body.GetProperty("round").GetRawText().Should()
            .NotContain(SecretRestaurantSeed.Secret.FoodPlaceId.ToString())
            .And.NotContain(FoodPlaceSeed.BurekBakery.Name)
            .And.NotContain(ImageSeed.DishPhoto.Id.ToString());
    }

    [Fact]
    public async Task Finished_round_shows_the_secret_and_how_the_others_did()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var solved = SecretRestaurantSeed.Rounds.Where(round => round.IsSolved).ToList();

        var today = await client.GetFromJsonAsync<SecretRestaurantDto>($"{Url}/today", JsonOptions);

        today!.Round!.IsSolved.Should().BeTrue();
        today.Round.Points.Should().Be(SecretRestaurantSeed.SecondExplorersSolvedRound.Points);
        today.Round.Secret!.Id.Should().Be(SecretRestaurantSeed.Secret.FoodPlaceId);
        today.Round.Statistics.Should().Be(new DayStatisticsDto(
            SecretRestaurantSeed.Rounds.Length, solved.Count, solved.Average(round => round.Guesses.Count)));
    }

    [Fact]
    public async Task Player_who_has_not_started_sees_no_round()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var today = await client.GetFromJsonAsync<SecretRestaurantDto>($"{Url}/today", JsonOptions);

        today!.IsAvailable.Should().BeTrue();
        today.Round.Should().BeNull();
    }

    [Fact]
    public async Task Opened_step_shows_only_a_part_of_the_photo()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var round = SecretRestaurantSeed.ExplorersRoundWithTwoMisses;

        var response = await client.GetAsync($"{Url}/rounds/{round.Id}/photo/{round.OpenedPhotoStep}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        using var part = SKBitmap.Decode(await response.Content.ReadAsByteArrayAsync());
        HasWhiteEdge(part).Should().BeFalse();
    }

    [Fact]
    public async Task Finished_round_opens_the_whole_photo()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var round = SecretRestaurantSeed.SecondExplorersSolvedRound;

        var photo = await client.GetByteArrayAsync($"{Url}/rounds/{round.Id}/photo/{round.OpenedPhotoStep}");

        using var whole = SKBitmap.Decode(photo);
        HasWhiteEdge(whole).Should().BeTrue();
    }

    [Fact]
    public async Task Step_of_the_photo_that_is_not_open_yet_is_refused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var round = SecretRestaurantSeed.ExplorersRoundWithTwoMisses;

        var response = await client.GetAsync($"{Url}/rounds/{round.Id}/photo/{round.OpenedPhotoStep + 1}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Photo_cannot_be_opened_through_the_round_of_another_player()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var round = SecretRestaurantSeed.SecondExplorersSolvedRound;

        var response = await client.GetAsync($"{Url}/rounds/{round.Id}/photo/{round.OpenedPhotoStep}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Discovered_places_show_which_stamps_are_collected()
    {
        var client = Factory.CreateClientFor(SecretRestaurantSeed.PlayerWithStamp, "explorer");
        var seeded = SecretRestaurantSeed.VisitedRound;

        var discovered = await client.GetFromJsonAsync<DiscoveredPlacesDto>($"{Url}/discovered", JsonOptions);

        discovered!.Position.Should().BeNull();
        var place = discovered.Places.Should().ContainSingle().Subject;
        place.RoundId.Should().Be(seeded.Id);
        place.Name.Should().Be(FoodPlaceSeed.BurekBakery.Name);
        place.ArrivedAt.Should().NotBeNull();
        place.VisitUntil.Should().Be(place.DiscoveredAt.AddDays(7));
    }

    [Fact]
    public async Task Unsolved_round_is_not_among_the_discovered_places()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var discovered = await client.GetFromJsonAsync<DiscoveredPlacesDto>($"{Url}/discovered", JsonOptions);

        discovered!.Places.Should().BeEmpty();
    }

    // The seeded photo is white only along its edge, which a cut part never reaches.
    private static bool HasWhiteEdge(SKBitmap photo) => photo.GetPixel(2, 2).Red > 200;
}
