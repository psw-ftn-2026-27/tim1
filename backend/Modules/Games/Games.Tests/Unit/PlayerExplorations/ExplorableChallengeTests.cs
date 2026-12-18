using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Xunit;

namespace Games.Tests.Unit.PlayerExplorations;

public sealed class ExplorableChallengeTests
{
    private static readonly ExplorableChallenge Quiz = new(Guid.NewGuid(), ChallengeType.Quiz, new Location(45.2551, 19.8451));

    // 0.0004° of latitude is about 44 m, 0.0005° about 56 m.
    [Theory]
    [InlineData(0, DiscoveredChallengeState.Available)]
    [InlineData(0.0004, DiscoveredChallengeState.Available)]
    [InlineData(0.0005, DiscoveredChallengeState.Discovered)]
    public void Discovered_challenge_is_available_within_50_meters(double latitudeOffset, DiscoveredChallengeState expected)
    {
        var position = new Location(Quiz.Location.Latitude + latitudeOffset, Quiz.Location.Longitude);

        var state = Quiz.StateFor(position, isSolved: false);

        state.Should().Be(expected);
    }

    [Fact]
    public void Solved_challenge_is_solved_even_when_the_player_stands_next_to_it()
    {
        var state = Quiz.StateFor(Quiz.Location, isSolved: true);

        state.Should().Be(DiscoveredChallengeState.Solved);
    }

    [Fact]
    public void Challenge_is_only_discovered_while_the_player_has_no_position()
    {
        var state = Quiz.StateFor(null, isSolved: false);

        state.Should().Be(DiscoveredChallengeState.Discovered);
    }
}
