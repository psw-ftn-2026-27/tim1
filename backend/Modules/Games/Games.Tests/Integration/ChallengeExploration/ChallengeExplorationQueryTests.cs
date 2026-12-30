using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ChallengeExploration;
using Games.Application.Compasses;
using Games.Application.LocationChallenges;
using Games.Domain.Compasses;
using Games.Domain.ExplorationAreas;
using Games.Domain.PlayerExplorations;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ChallengeExploration;

// The explorer and the conqueror never have a saved position: Games' tests cannot seed Exploration.
public sealed class ChallengeExplorationQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/exploration";

    public ChallengeExplorationQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Map_shows_only_the_challenges_the_player_has_discovered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PlayerExplorationSeed.ExplorersOldTownExploration;

        var map = await client.GetFromJsonAsync<ExplorationMapDto>($"{Url}/map", JsonOptions);

        map!.Position.Should().BeNull();
        map.Compass.Should().BeNull();
        map.Challenges.Select(challenge => challenge.Id)
            .Should().BeEquivalentTo(seeded.Discoveries.Select(discovery => discovery.ChallengeId));
        map.Challenges.Should().OnlyContain(challenge =>
            challenge.State == DiscoveredChallengeState.Discovered && challenge.DistanceMeters == null);
        map.Summary.DiscoveredCount.Should().Be(seeded.Discoveries.Count);
        map.Summary.SolvedCount.Should().Be(0);
    }

    [Fact]
    public async Task Map_marks_the_discovered_challenges_the_player_has_solved()
    {
        var client = Factory.CreateClientFor(PlayerExplorationSeed.OldTownConqueror, "explorer");
        var seeded = PlayerExplorationSeed.ConquerorsOldTownExploration;

        var map = await client.GetFromJsonAsync<ExplorationMapDto>($"{Url}/map", JsonOptions);

        map!.Challenges.Should().HaveCount(seeded.Discoveries.Count)
            .And.OnlyContain(challenge => challenge.State == DiscoveredChallengeState.Solved);
        map.Summary.SolvedCount.Should().Be(seeded.Discoveries.Count);
        map.Summary.SolvedPercentage.Should().Be(100);
        map.Summary.LastDiscoveredAt.Should().BeCloseTo(
            seeded.Discoveries.Max(discovery => discovery.DiscoveredAt), TimeSpan.FromMilliseconds(1));
    }

    // The test saves the position first, because Games' tests cannot seed it in Exploration. At the
    // old town hunt the nearest undiscovered challenge is the landmark walk, about 750 m south-west.
    [Fact]
    public async Task Compass_points_toward_the_nearest_undiscovered_challenge()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var position = ExplorableChallengeSeed.OldTownHunt.Location;
        await client.PutAsJsonAsync($"{Url}/position", new SaveExplorationPositionDto(position.Latitude, position.Longitude));

        var map = await client.GetFromJsonAsync<ExplorationMapDto>($"{Url}/map", JsonOptions);

        map!.Position.Should().Be(new LocationDto(position.Latitude, position.Longitude));
        map.Compass.Should().Be(new CompassReadingDto(CompassDirection.SouthWest, DistanceBand.Near));
        map.Challenges.Should().ContainSingle(challenge => challenge.Id == ExplorableChallengeSeed.OldTownHunt.Id)
            .Which.State.Should().Be(DiscoveredChallengeState.Available);
        map.Challenges.Should().ContainSingle(challenge => challenge.Id == ExplorableChallengeSeed.SquareHunt.Id)
            .Which.State.Should().Be(DiscoveredChallengeState.Discovered);
    }

    [Fact]
    public async Task Player_sees_the_progress_in_every_published_area()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var area = ExplorationAreaSeed.PublishedOldTownArea;
        var seeded = PlayerExplorationSeed.ExplorersOldTownExploration;

        var areas = await client.GetFromJsonAsync<List<AreaProgressDto>>($"{Url}/areas", JsonOptions);

        areas.Should().NotBeNull();
        areas!.Select(progress => progress.AreaId).Should().BeEquivalentTo(
            ExplorationAreaSeed.All.Where(seed => seed.Status == ExplorationAreaStatus.Published).Select(seed => seed.Id));
        var progress = areas!.Single(progress => progress.AreaId == area.Id);
        progress.DiscoveredCount.Should().Be(seeded.Discoveries.Count);
        progress.SolvedCount.Should().Be(0);
        progress.Status.Should().Be(AreaProgressStatus.Exploring);
        progress.StartedAt.Should().BeCloseTo(seeded.Discoveries[0].DiscoveredAt, TimeSpan.FromMilliseconds(1));
        progress.ConqueredAt.Should().BeNull();
    }

    [Fact]
    public async Task Player_who_solved_every_challenge_of_an_area_has_conquered_it()
    {
        var client = Factory.CreateClientFor(PlayerExplorationSeed.OldTownConqueror, "explorer");

        var areas = await client.GetFromJsonAsync<List<AreaProgressDto>>($"{Url}/areas", JsonOptions);

        var progress = areas!.Single(progress => progress.AreaId == ExplorationAreaSeed.PublishedOldTownArea.Id);
        progress.Status.Should().Be(AreaProgressStatus.Conquered);
        progress.SolvedCount.Should().Be(progress.TotalCount);
        progress.ConqueredAt.Should().BeCloseTo(
            ChallengeCompletionSeed.ConquerorSolvedLandmarkWalk.CompletedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Leaderboard_ranks_players_by_solved_challenges_and_marks_the_conqueror()
    {
        var client = Factory.CreateClientFor(PlayerExplorationSeed.OldTownConqueror, "explorer");
        var area = ExplorationAreaSeed.PublishedOldTownArea;

        var leaderboard = await client.GetFromJsonAsync<AreaLeaderboardDto>(
            $"{Url}/areas/{area.Id}/leaderboard", JsonOptions);

        var entries = leaderboard!.Entries.Items;
        entries[0].PlayerId.Should().Be(PlayerExplorationSeed.OldTownConqueror);
        entries[0].IsConqueror.Should().BeTrue();
        entries[0].IsCurrentPlayer.Should().BeTrue();
        entries[0].SolvedCount.Should().Be(leaderboard.ChallengeCount);
        entries.Should().ContainSingle(entry => entry.PlayerId == WellKnownUsers.SecondExplorer)
            .Which.Should().Match<AreaLeaderboardEntryDto>(entry => entry.SolvedCount == 1 && !entry.IsConqueror);
        entries.Select(entry => entry.Rank).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Leaderboard_shows_the_username_of_a_player_and_none_for_an_account_that_does_not_exist()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var area = ExplorationAreaSeed.PublishedOldTownArea;

        var leaderboard = await client.GetFromJsonAsync<AreaLeaderboardDto>(
            $"{Url}/areas/{area.Id}/leaderboard", JsonOptions);

        var entries = leaderboard!.Entries.Items;
        entries.Single(entry => entry.PlayerId == PlayerExplorationSeed.OldTownConqueror)
            .PlayerName.Should().Be(DemoUsers.ThirdExplorerUsername);
        entries.Single(entry => entry.PlayerId == WellKnownUsers.SecondExplorer).PlayerName.Should().BeEmpty();
    }

    [Fact]
    public async Task Leaderboard_of_an_archived_area_ignores_challenges_solved_after_it_was_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var area = ExplorationAreaSeed.ArchivedOldTownArea;

        var leaderboard = await client.GetFromJsonAsync<AreaLeaderboardDto>(
            $"{Url}/areas/{area.Id}/leaderboard", JsonOptions);

        leaderboard!.Status.Should().Be(ExplorationAreaStatus.Archived);
        leaderboard.Entries.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Leaderboard_of_an_archived_area_counts_only_the_challenges_it_held_when_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var area = ExplorationAreaSeed.ArchivedOldTownArea;

        var leaderboard = await client.GetFromJsonAsync<AreaLeaderboardDto>(
            $"{Url}/areas/{area.Id}/leaderboard", JsonOptions);

        leaderboard!.ChallengeCount.Should().Be(area.ArchivedChallengeIds.Count);
        leaderboard.ChallengeCount.Should().BeLessThan(
            ExplorableChallengeSeed.All.Count(challenge => area.Boundary.Contains(challenge.Location)));
    }

    [Fact]
    public async Task Leaderboard_of_a_draft_area_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/areas/{ExplorationAreaSeed.DraftFortressArea.Id}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
