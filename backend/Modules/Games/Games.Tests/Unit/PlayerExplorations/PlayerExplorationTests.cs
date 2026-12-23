using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Xunit;

namespace Games.Tests.Unit.PlayerExplorations;

public sealed class PlayerExplorationTests
{
    // One degree of latitude is about 111.2 km, so 0.0027° is about 300 m and 0.0054° about 600 m.
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly ExplorableChallenge QuizAt300Meters = new(Guid.NewGuid(), ChallengeType.Quiz, new Location(45.2578, 19.8451));
    private static readonly ExplorableChallenge SocialAt600Meters = new(Guid.NewGuid(), ChallengeType.Social, new Location(45.2605, 19.8451));
    private static readonly ExplorableChallenge LocationAtTheSquare = new(Guid.NewGuid(), ChallengeType.Location, Square);
    private static readonly DateTime Morning = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Noon = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Player_discovers_every_published_challenge_within_500_meters_of_the_position()
    {
        var exploration = new PlayerExploration(Guid.NewGuid());

        exploration.Discover(Square, [QuizAt300Meters, SocialAt600Meters, LocationAtTheSquare], Morning);

        exploration.Discoveries.Select(discovery => (discovery.ChallengeId, discovery.ChallengeType, discovery.DiscoveredAt))
            .Should().BeEquivalentTo([
                (QuizAt300Meters.Id, ChallengeType.Quiz, Morning),
                (LocationAtTheSquare.Id, ChallengeType.Location, Morning)
            ]);
    }

    [Fact]
    public void Challenge_discovered_again_keeps_its_first_discovery_time()
    {
        var exploration = new PlayerExploration(Guid.NewGuid());
        exploration.Discover(Square, [QuizAt300Meters], Morning);

        exploration.Discover(Square, [QuizAt300Meters], Noon);

        exploration.Discoveries.Should().ContainSingle().Which.DiscoveredAt.Should().Be(Morning);
    }

    [Fact]
    public void Discovered_challenge_stays_discovered_when_the_player_walks_away()
    {
        var exploration = new PlayerExploration(Guid.NewGuid());
        exploration.Discover(Square, [LocationAtTheSquare], Morning);

        exploration.Discover(new Location(45.3, 19.9), [LocationAtTheSquare], Noon);

        exploration.HasDiscovered(LocationAtTheSquare.Id).Should().BeTrue();
    }

    [Fact]
    public void Summary_counts_discoveries_per_type_and_how_many_of_them_are_solved()
    {
        var exploration = new PlayerExploration(Guid.NewGuid());
        exploration.Discover(Square, [LocationAtTheSquare], Morning);
        exploration.Discover(Square, [QuizAt300Meters], Noon);

        var summary = exploration.Summarize([QuizAt300Meters.Id, SocialAt600Meters.Id]);

        summary.DiscoveredByType.Should().BeEquivalentTo([
            new ChallengeTypeCount(ChallengeType.Quiz, 1),
            new ChallengeTypeCount(ChallengeType.Social, 0),
            new ChallengeTypeCount(ChallengeType.Location, 1)
        ]);
        summary.DiscoveredCount.Should().Be(2);
        summary.SolvedCount.Should().Be(1);
        summary.SolvedPercentage.Should().Be(50);
        summary.LastDiscoveredAt.Should().Be(Noon);
    }

    [Fact]
    public void Summary_of_a_player_who_discovered_nothing_has_no_last_discovery()
    {
        var exploration = new PlayerExploration(Guid.NewGuid());

        var summary = exploration.Summarize([QuizAt300Meters.Id]);

        summary.DiscoveredCount.Should().Be(0);
        summary.SolvedCount.Should().Be(0);
        summary.SolvedPercentage.Should().Be(0);
        summary.LastDiscoveredAt.Should().BeNull();
    }
}
