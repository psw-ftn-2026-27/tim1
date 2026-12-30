using FluentAssertions;
using Games.Domain.GuessingRounds;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class GuessingRoundTests
{
    private static readonly Guid SecretPlaceId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
    private static readonly RevealedHint Hint = new(1, DistanceRing.Within1Kilometer);

    [Theory]
    [InlineData("2026-12-31T22:59:00Z", "2026-12-31")]
    [InlineData("2026-12-31T23:00:00Z", "2027-01-01")]
    [InlineData("2026-07-01T22:00:00Z", "2026-07-02")]
    public void Round_belongs_to_the_date_in_Belgrade(string startedAt, string expectedDate)
    {
        var round = new GuessingRound(
            Guid.NewGuid(), new SecretPlace(SecretPlaceId, 0), DateTime.Parse(startedAt).ToUniversalTime());

        round.Date.Should().Be(DateOnly.Parse(expectedDate));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(2, 3)]
    [InlineData(4, 1)]
    public void Fewer_misses_before_the_discovery_bring_more_points(int missCount, int expectedPoints)
    {
        var round = RoundWithMisses(missCount);

        round.Guess(SecretPlaceId, Hint, Now);

        round.IsSolved.Should().BeTrue();
        round.FinishedAt.Should().Be(Now);
        round.Points.Should().Be(expectedPoints);
    }

    [Fact]
    public void Fifth_miss_ends_the_round_without_points()
    {
        var round = RoundWithMisses(4);

        round.Guess(Guid.NewGuid(), Hint, Now);

        round.IsFinished.Should().BeTrue();
        round.IsSolved.Should().BeFalse();
        round.Points.Should().Be(0);
    }

    [Fact]
    public void Finished_round_takes_no_more_guesses()
    {
        var round = SolvedRound();

        var guess = () => round.Guess(Guid.NewGuid(), Hint, Now);

        guess.Should().Throw<DomainException>();
        round.Guesses.Should().HaveCount(1);
    }

    [Fact]
    public void Same_place_cannot_be_guessed_twice()
    {
        var round = RoundWithMisses(1);

        var guess = () => round.Guess(round.Guesses[0].FoodPlaceId, Hint, Now);

        guess.Should().Throw<DomainException>();
        round.Guesses.Should().HaveCount(1);
    }

    [Fact]
    public void Distance_is_revealed_from_the_third_miss_on()
    {
        var round = RoundWithMisses(4);

        round.Guesses.Select(guess => guess.Hint.Ring)
            .Should().Equal(null, null, DistanceRing.Within1Kilometer, DistanceRing.Within1Kilometer);
    }

    [Fact]
    public void Every_miss_opens_one_step_of_the_photo()
    {
        var round = RoundWithMisses(3);

        round.OpenedPhotoStep.Should().Be(3);
    }

    [Fact]
    public void End_of_the_round_opens_the_whole_photo()
    {
        var round = SolvedRound();

        round.OpenedPhotoStep.Should().Be(SecretPlace.LastPhotoStep);
    }

    [Fact]
    public void Every_request_for_directions_is_counted()
    {
        var round = SolvedRound();

        round.RequestDirections();
        round.RequestDirections();

        round.DirectionsCount.Should().Be(2);
    }

    [Fact]
    public void Directions_are_given_only_to_a_discovered_place()
    {
        var round = RoundWithMisses(GuessingRound.MaxGuesses);

        var request = () => round.RequestDirections();

        request.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(50, 7)]
    [InlineData(0, 0)]
    public void Player_collects_the_stamp_close_to_the_place_and_in_time(double distanceMeters, int daysLater)
    {
        var round = SolvedRound();
        var arrivedAt = Now.AddDays(daysLater);

        round.Arrive(distanceMeters, arrivedAt);

        round.Arrival.Should().Be(new Arrival(arrivedAt, distanceMeters));
    }

    [Theory]
    [InlineData(50.1, 0)]
    [InlineData(10, 7.1)]
    public void Player_too_far_or_too_late_gets_no_stamp(double distanceMeters, double daysLater)
    {
        var round = SolvedRound();

        var arrive = () => round.Arrive(distanceMeters, Now.AddDays(daysLater));

        arrive.Should().Throw<DomainException>();
        round.Arrival.Should().BeNull();
    }

    [Fact]
    public void Stamp_is_collected_only_once()
    {
        var round = SolvedRound();
        round.Arrive(10, Now);

        var arrive = () => round.Arrive(10, Now.AddDays(1));

        arrive.Should().Throw<DomainException>();
    }

    [Fact]
    public void Place_that_was_not_discovered_gives_no_stamp()
    {
        var round = RoundWithMisses(GuessingRound.MaxGuesses);

        var arrive = () => round.Arrive(10, Now);

        arrive.Should().Throw<DomainException>();
    }

    private static GuessingRound SolvedRound()
    {
        var round = RoundWithMisses(0);
        round.Guess(SecretPlaceId, Hint, Now);
        return round;
    }

    private static GuessingRound RoundWithMisses(int missCount)
    {
        var round = new GuessingRound(Guid.NewGuid(), new SecretPlace(SecretPlaceId, 0), Now.AddMinutes(-5));
        for (var miss = 0; miss < missCount; miss++)
        {
            round.Guess(Guid.NewGuid(), Hint, Now);
        }
        return round;
    }
}
