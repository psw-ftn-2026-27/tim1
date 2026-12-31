using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ChallengeExploration;
using Games.Application.SecretRestaurant;
using Games.Domain.ChallengeCompletions;
using Games.Domain.GuessingRounds;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SecretRestaurant;

public sealed class SecretRestaurantCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/secret-restaurant";

    public SecretRestaurantCommandTests(GamesApiFactory factory) : base(factory, SecretRestaurantSeed.All) { }

    [Fact]
    public async Task Every_player_starts_a_round_of_their_own()
    {
        var playerId = Guid.NewGuid();
        var client = Factory.CreateClientFor(playerId, "explorer");

        var response = await client.PostAsync($"{Url}/today/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var round = assertContext.GuessingRounds.Single(round => round.PlayerId == playerId);
        round.Date.Should().Be(GuessingRound.DateAt(DateTime.UtcNow));
        FoodPlaceSeed.All.Select(place => place.Id).Should().Contain(round.Secret.FoodPlaceId);
        round.Guesses.Should().BeEmpty();
    }

    [Fact]
    public async Task Starting_again_keeps_the_round_and_its_misses()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{Url}/today/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var round = assertContext.GuessingRounds.Single(round => round.PlayerId == WellKnownUsers.Explorer);
        round.Id.Should().Be(SecretRestaurantSeed.ExplorersRoundWithTwoMisses.Id);
        round.Guesses.Should().HaveCount(2);
    }

    [Fact]
    public async Task Third_miss_is_saved_with_the_shared_labels_and_the_distance()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var guessed = FoodPlaceSeed.PljeskavicaGrill;

        var response = await client.PostAsJsonAsync($"{Url}/today/guesses", new GuessPlaceDto(guessed.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var round = assertContext.GuessingRounds.Single(round => round.PlayerId == WellKnownUsers.Explorer);
        var guess = round.Guesses.Single(guess => guess.Number == 3);
        guess.FoodPlaceId.Should().Be(guessed.Id);
        guess.IsCorrect.Should().BeFalse();
        guess.Hint.Should().Be(new RevealedHint(2, DistanceRing.Within3Kilometers));
        round.FinishedAt.Should().BeNull();
    }

    [Fact]
    public async Task Correct_guess_finishes_the_round()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(
            $"{Url}/today/guesses", new GuessPlaceDto(SecretRestaurantSeed.Secret.FoodPlaceId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var round = assertContext.GuessingRounds.Single(round => round.PlayerId == WellKnownUsers.Explorer);
        round.IsSolved.Should().BeTrue();
        round.FinishedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Place_cannot_be_guessed_twice()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(
            $"{Url}/today/guesses", new GuessPlaceDto(FoodPlaceSeed.PretzelBakery.Id));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Single(round => round.PlayerId == WellKnownUsers.Explorer)
            .Guesses.Should().HaveCount(2);
    }

    [Fact]
    public async Task Player_who_has_not_started_cannot_guess()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var roundCountBefore = arrangeContext.GuessingRounds.Count();

        var response = await client.PostAsJsonAsync(
            $"{Url}/today/guesses", new GuessPlaceDto(FoodPlaceSeed.CoffeeCafe.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Count().Should().Be(roundCountBefore);
    }

    [Theory]
    [InlineData("today/start")]
    [InlineData("today/guesses")]
    public async Task Only_an_explorer_can_play(string action)
    {
        var visitor = Factory.CreateClient();
        var administrator = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var guess = new GuessPlaceDto(FoodPlaceSeed.CoffeeCafe.Id);

        var responses = await Task.WhenAll(
            visitor.PostAsJsonAsync($"{Url}/{action}", guess),
            administrator.PostAsJsonAsync($"{Url}/{action}", guess));

        responses.Select(response => response.StatusCode)
            .Should().Equal(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Request_for_directions_to_a_discovered_place_is_counted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var round = SecretRestaurantSeed.SecondExplorersSolvedRound;

        var response = await client.PostAsync($"{Url}/rounds/{round.Id}/directions", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Single(stored => stored.Id == round.Id)
            .DirectionsCount.Should().Be(round.DirectionsCount + 1);
    }

    // The test saves the position first, because Games' tests cannot seed it in Exploration.
    [Fact]
    public async Task Player_at_the_discovered_place_gets_the_stamp_and_the_experience_points()
    {
        var client = Factory.CreateClientFor(SecretRestaurantSeed.PlayerReadyToVisit, "explorer");
        var round = SecretRestaurantSeed.SolvedRoundReadyToVisit;
        var place = FoodPlaceSeed.BurekBakery;
        await client.PutAsJsonAsync("/api/games/exploration/position", new SaveExplorationPositionDto(
            place.Location.Latitude, place.Location.Longitude));

        var response = await client.PostAsync($"{Url}/rounds/{round.Id}/arrival", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Single(stored => stored.Id == round.Id).Arrival.Should().NotBeNull();
        var completion = assertContext.ChallengeCompletions
            .Single(completion => completion.PlayerId == SecretRestaurantSeed.PlayerReadyToVisit);
        completion.ChallengeId.Should().Be(round.Id);
        completion.ChallengeType.Should().Be(ChallengeType.SecretRestaurant);
        completion.ExperiencePointsAwarded.Should().Be(PlaceArrival.ExperiencePoints);
    }

    [Fact]
    public async Task Player_without_a_saved_position_gets_no_stamp()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var round = SecretRestaurantSeed.SecondExplorersSolvedRound;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var completionCountBefore = arrangeContext.ChallengeCompletions.Count();

        var response = await client.PostAsync($"{Url}/rounds/{round.Id}/arrival", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Single(stored => stored.Id == round.Id).Arrival.Should().BeNull();
        assertContext.ChallengeCompletions.Count().Should().Be(completionCountBefore);
    }

    [Fact]
    public async Task Stamp_cannot_be_collected_in_the_round_of_another_player()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var round = SecretRestaurantSeed.SecondExplorersSolvedRound;

        var response = await client.PostAsync($"{Url}/rounds/{round.Id}/arrival", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Single(stored => stored.Id == round.Id).Arrival.Should().BeNull();
    }
}
