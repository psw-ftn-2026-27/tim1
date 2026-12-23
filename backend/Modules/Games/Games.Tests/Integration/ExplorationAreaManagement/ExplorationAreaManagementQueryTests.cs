using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ExplorableChallenges;
using Games.Application.ExplorationAreaManagement;
using Games.Application.ExplorationAreas;
using Games.Application.LocationChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.PlayerExplorations;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ExplorationAreaManagement;

public sealed class ExplorationAreaManagementQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/exploration-areas";

    public ExplorationAreaManagementQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_every_area_with_its_state_and_the_published_challenges_inside_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var expected = ExplorationAreaSeed.All.Select(area => new ExplorationAreaSummaryDto(
            area.Id,
            area.Name,
            area.Status,
            area.Boundary.RadiusMeters,
            ExplorableChallengeSeed.All.Count(challenge => area.Boundary.Contains(challenge.Location))));

        var areas = await client.GetFromJsonAsync<List<ExplorationAreaSummaryDto>>(Url, JsonOptions);

        areas.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Administrator_gets_an_area_with_its_circle()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.ArchivedOldTownArea;

        var area = await client.GetFromJsonAsync<ExplorationAreaDto>($"{Url}/{seeded.Id}", JsonOptions);

        area.Should().BeEquivalentTo(
            new ExplorationAreaDto(
                seeded.Id,
                seeded.Name,
                seeded.Description,
                new LocationDto(seeded.Boundary.Center.Latitude, seeded.Boundary.Center.Longitude),
                seeded.Boundary.RadiusMeters,
                seeded.Status,
                seeded.ArchivedAt,
                seeded.ArchivedChallengeIds),
            options => options
                .Using<DateTime>(date => date.Subject.Should().BeCloseTo(date.Expectation, TimeSpan.FromTicks(10)))
                .WhenTypeIs<DateTime>());
    }

    [Fact]
    public async Task Area_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{Url}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Statistics_sum_up_how_players_explore_an_area()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var area = ExplorationAreaSeed.PublishedOldTownArea;
        var areaChallenges = ExplorableChallengeSeed.All.Where(challenge => area.Boundary.Contains(challenge.Location)).ToList();
        var areaChallengeIds = areaChallenges.Select(challenge => challenge.Id).ToList();

        var statistics = await client.GetFromJsonAsync<ExplorationAreaStatisticsDto>(
            $"{Url}/{area.Id}/statistics", JsonOptions);

        statistics!.AreaId.Should().Be(area.Id);
        statistics.ChallengeCount.Should().Be(areaChallenges.Count);
        statistics.ChallengesByType.Should().BeEquivalentTo(ExplorableChallenge.Types.Select(type =>
            new ChallengeTypeCountDto(type, areaChallenges.Count(challenge => challenge.Type == type))));
        statistics.DiscoveringPlayerCount.Should().Be(PlayerExplorationSeed.All.Count(exploration =>
            exploration.Discoveries.Any(discovery => areaChallengeIds.Contains(discovery.ChallengeId))));
        statistics.ConqueredPercentage.Should().BeInRange(1, 99);
        statistics.AverageMinutesToSolve.Should().BePositive();
        areaChallengeIds.Should().Contain(statistics.MostDiscoveredLeastSolved!.ChallengeId);
    }

    [Fact]
    public async Task Explorer_does_not_see_area_statistics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{ExplorationAreaSeed.PublishedOldTownArea.Id}/statistics");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
