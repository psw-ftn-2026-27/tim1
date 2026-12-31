using FluentAssertions;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;
using Games.Domain.LocationChallenges;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class PlaceInterestCalculatorTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
    private static readonly RevealedHint Hint = new(1, DistanceRing.Within1Kilometer);
    private static readonly FoodPlace Bakery = new("Pekara Kod mosta", new Location(45.2551, 19.8451),
        KitchenKind.Bakery, "Burek sa sirom", "Hrskav, sa mladim sirom.",
        [DishLabel.Hot, DishLabel.FromTheOven], Guid.NewGuid());

    [Fact]
    public void Interest_sums_up_everything_the_players_did_for_a_place()
    {
        var arrived = Round(missCount: 0, solved: true);
        arrived.RequestDirections();
        arrived.RequestDirections();
        arrived.Arrive(10, Now);
        var discovered = Round(missCount: 3, solved: true);
        var failed = Round(missCount: 5, solved: false);

        var interest = new PlaceInterestCalculator().Calculate([Bakery], [arrived, discovered, failed]);

        interest.Should().Equal(new PlaceInterest(Bakery.Id, SeenCount: 3, DiscoveredCount: 2,
            AverageGuesses: 2.5, DirectionsCount: 2, ArrivalCount: 1, ArrivalRatePercent: 50));
    }

    [Fact]
    public void Place_that_was_not_the_secret_has_no_interest_yet()
    {
        var interest = new PlaceInterestCalculator().Calculate([Bakery], []);

        interest.Should().Equal(new PlaceInterest(Bakery.Id, 0, 0, null, 0, 0, null));
    }

    private static GuessingRound Round(int missCount, bool solved)
    {
        var round = new GuessingRound(Guid.NewGuid(), new SecretPlace(Bakery.Id, 0), Now.AddMinutes(-5));
        for (var miss = 0; miss < missCount; miss++)
        {
            round.Guess(Guid.NewGuid(), Hint, Now);
        }
        if (solved)
        {
            round.Guess(Bakery.Id, Hint, Now);
        }
        return round;
    }
}
