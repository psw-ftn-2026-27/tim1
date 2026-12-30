using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ChallengeExploration;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ChallengeExploration;

// Saving a position also writes it to Exploration, which Games' tests cannot reset, so these tests
// save positions only for new players and for the wandering player, whose position no test reads.
public sealed class ChallengeExplorationCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/exploration/position";

    private static readonly SaveExplorationPositionDto AtTheOldTownHunt = new(
        ExplorableChallengeSeed.OldTownHunt.Location.Latitude, ExplorableChallengeSeed.OldTownHunt.Location.Longitude);

    public ChallengeExplorationCommandTests(GamesApiFactory factory) : base(factory) { }

    // Within 500 m of the old town hunt there are only the old town hunt and the square hunt.
    [Fact]
    public async Task New_player_who_sets_a_position_discovers_the_published_challenges_within_500_m()
    {
        var playerId = Guid.NewGuid();
        var client = Factory.CreateClientFor(playerId, "explorer");

        var response = await client.PutAsJsonAsync(Url, AtTheOldTownHunt);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var exploration = assertContext.PlayerExplorations.Single(exploration => exploration.PlayerId == playerId);
        exploration.Discoveries.Select(discovery => discovery.ChallengeId).Should().BeEquivalentTo(
            [ExplorableChallengeSeed.OldTownHunt.Id, ExplorableChallengeSeed.SquareHunt.Id]);
        exploration.Discoveries.Should().OnlyContain(discovery =>
            discovery.DiscoveredAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Player_who_moves_on_keeps_the_challenges_discovered_earlier()
    {
        var seeded = PlayerExplorationSeed.WanderingPlayersFortressExploration;
        var client = Factory.CreateClientFor(seeded.PlayerId, "explorer");

        var response = await client.PutAsJsonAsync(Url, AtTheOldTownHunt);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var exploration = assertContext.PlayerExplorations.AsNoTracking().Single(exploration => exploration.Id == seeded.Id);
        exploration.Discoveries.Select(discovery => discovery.ChallengeId).Should().BeEquivalentTo(
            seeded.Discoveries.Select(discovery => discovery.ChallengeId)
                .Append(ExplorableChallengeSeed.OldTownHunt.Id)
                .Append(ExplorableChallengeSeed.SquareHunt.Id));
        exploration.Discoveries.Where(discovery => seeded.HasDiscovered(discovery.ChallengeId))
            .Select(discovery => discovery.DiscoveredAt)
            .Should().AllSatisfy(discoveredAt => discoveredAt.Should().BeCloseTo(
                seeded.Discoveries[0].DiscoveredAt, TimeSpan.FromMilliseconds(1)));
    }

    [Fact]
    public async Task Position_outside_the_latitude_range_is_not_saved_and_discovers_nothing()
    {
        var playerId = Guid.NewGuid();
        var client = Factory.CreateClientFor(playerId, "explorer");

        var response = await client.PutAsJsonAsync(Url, new SaveExplorationPositionDto(91, 19.8451));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PlayerExplorations.Any(exploration => exploration.PlayerId == playerId).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_set_an_exploration_position()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(Url, AtTheOldTownHunt);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_set_an_exploration_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(Url, AtTheOldTownHunt);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
