using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PlaceInterest;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PlaceInterest;

public sealed class PlaceInterestQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/food-places/interest";

    public PlaceInterestQueryTests(GamesApiFactory factory) : base(factory, SecretRestaurantSeed.All) { }

    [Fact]
    public async Task Administrator_sees_the_interest_in_every_place_for_the_month()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var date = SecretRestaurantSeed.Rounds[0].Date;
        var solved = SecretRestaurantSeed.Rounds.Where(round => round.IsSolved).ToList();

        var report = await client.GetFromJsonAsync<List<PlaceInterestDto>>(
            $"{Url}?year={date.Year}&month={date.Month}", JsonOptions);

        report!.Select(row => row.FoodPlaceId).Should().BeEquivalentTo(FoodPlaceSeed.All.Select(place => place.Id));
        var secret = report![0];
        secret.FoodPlaceId.Should().Be(SecretRestaurantSeed.Secret.FoodPlaceId);
        secret.SeenCount.Should().Be(SecretRestaurantSeed.Rounds.Length);
        secret.DiscoveredCount.Should().Be(solved.Count);
        secret.DirectionsCount.Should().Be(solved.Sum(round => round.DirectionsCount));
        secret.ArrivalCount.Should().Be(solved.Count(round => round.Arrival is not null));
    }

    [Fact]
    public async Task Rounds_of_another_month_are_left_out()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var lastMonth = SecretRestaurantSeed.Rounds[0].Date.AddMonths(-1);

        var report = await client.GetFromJsonAsync<List<PlaceInterestDto>>(
            $"{Url}?year={lastMonth.Year}&month={lastMonth.Month}", JsonOptions);

        report.Should().NotBeEmpty().And.OnlyContain(row => row.SeenCount == 0);
    }

    [Theory]
    [InlineData("explorer", 12, HttpStatusCode.Forbidden)]
    [InlineData("administrator", 13, HttpStatusCode.BadRequest)]
    public async Task Report_is_refused_to_players_and_for_a_month_that_does_not_exist(
        string role, int month, HttpStatusCode expectedStatus)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.GetAsync($"{Url}?year=2026&month={month}");

        response.StatusCode.Should().Be(expectedStatus);
    }
}
