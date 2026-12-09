using System.Net;
using System.Net.Http.Json;
using Exploration.Contracts;
using FluentAssertions;
using Games.Application.LocationChallengeSolving;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.LocationChallengeSolving;

public sealed class LocationChallengeSolvingCommandTests : BaseIntegrationTest
{
    private static readonly string ActivateUrl =
        $"/api/games/location-challenges/{LocationChallengeSeed.PublishedOldTownHunt.Id}/activate";

    private static readonly string CheckUrl =
        $"/api/games/location-challenges/{LocationChallengeSeed.PublishedSquareHunt.Id}/attempt/check";

    private const string PositionUrl = "/api/games/location-challenges/position";

    private const string ExplorationPositionUrl = "/api/exploration/user-positions/mine";

    public LocationChallengeSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    // Each position test uses a new explorer, so the well-known explorers keep having no position.
    [Fact]
    public async Task Position_saved_on_the_challenge_map_becomes_the_explorers_current_position()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var position = new SaveLocationChallengePositionDto(45.25505, 19.84515);

        var response = await client.PutAsJsonAsync(PositionUrl, position);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await client.GetFromJsonAsync<UserPositionDto>(ExplorationPositionUrl);
        saved.Should().NotBeNull();
        saved!.Latitude.Should().Be(position.Latitude);
        saved.Longitude.Should().Be(position.Longitude);
    }

    [Fact]
    public async Task Position_outside_the_valid_coordinates_is_not_saved()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var position = new SaveLocationChallengePositionDto(91, 19.84515);

        var response = await client.PutAsJsonAsync(PositionUrl, position);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var saved = await client.GetAsync(ExplorationPositionUrl);
        saved.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_save_a_position()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(PositionUrl, new SaveLocationChallengePositionDto(45.25, 19.84));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_save_a_position()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(PositionUrl, new SaveLocationChallengePositionDto(45.25, 19.84));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Games' tests never seed Exploration, so no explorer has a saved position here.
    [Fact]
    public async Task Explorer_without_a_saved_position_cannot_activate_a_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var attemptCountBefore = arrangeContext.LocationChallengeAttempts.Count();

        var response = await client.PostAsync(ActivateUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.LocationChallengeAttempts.Count().Should().Be(attemptCountBefore);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_activate_a_location_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(ActivateUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_activate_a_location_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(ActivateUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // A successful check needs a saved position, which Games' tests cannot seed, so the
    // discovery rules are covered by the unit tests of LocationDiscovery.
    [Fact]
    public async Task Explorer_without_a_saved_position_cannot_check_a_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = LocationChallengeAttemptSeed.ExplorersSquareAttemptWithOnePointDiscovered;

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var attempt = assertContext.LocationChallengeAttempts.Single(attempt => attempt.Id == seeded.Id);
        attempt.DiscoveredPointIds.Should().BeEquivalentTo(seeded.DiscoveredPointIds);
        attempt.SolvedAt.Should().BeNull();
    }

    [Fact]
    public async Task Explorer_cannot_check_a_location_in_a_challenge_they_have_not_activated()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var challenge = LocationChallengeSeed.PublishedOldTownHunt;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var completionCountBefore = arrangeContext.ChallengeCompletions.Count();

        var response = await client.PostAsync($"/api/games/location-challenges/{challenge.Id}/attempt/check", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.LocationChallengeAttempts
            .Any(attempt => attempt.ChallengeId == challenge.Id && attempt.UserId == WellKnownUsers.SecondExplorer)
            .Should().BeFalse();
        assertContext.ChallengeCompletions.Count().Should().Be(completionCountBefore);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_check_a_location()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_a_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(CheckUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
