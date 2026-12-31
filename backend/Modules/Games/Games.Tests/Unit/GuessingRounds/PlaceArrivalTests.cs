using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class PlaceArrivalTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
    private static readonly FoodPlace Bakery = new("Pekara Kod mosta", new Location(45.2551, 19.8451),
        KitchenKind.Bakery, "Burek sa sirom", "Hrskav, sa mladim sirom.",
        [DishLabel.Hot, DishLabel.FromTheOven], Guid.NewGuid());

    [Fact]
    public void Arrival_awards_the_experience_points_of_the_round()
    {
        var round = SolvedRound(Bakery.Id);

        var completion = new PlaceArrival().Confirm(round, Bakery, Bakery.Location, Now);

        completion.PlayerId.Should().Be(round.PlayerId);
        completion.ChallengeId.Should().Be(round.Id);
        completion.ChallengeType.Should().Be(ChallengeType.SecretRestaurant);
        completion.ExperiencePointsAwarded.Should().Be(PlaceArrival.ExperiencePoints);
        round.Arrival!.ArrivedAt.Should().Be(Now);
    }

    // 0.0005 degrees of latitude is about 56 m.
    [Fact]
    public void Position_too_far_from_the_place_is_not_an_arrival()
    {
        var round = SolvedRound(Bakery.Id);

        var confirm = () => new PlaceArrival().Confirm(round, Bakery, new Location(45.2556, 19.8451), Now);

        confirm.Should().Throw<DomainException>();
        round.Arrival.Should().BeNull();
    }

    [Fact]
    public void Arrival_at_another_place_does_not_count()
    {
        var round = SolvedRound(Guid.NewGuid());

        var confirm = () => new PlaceArrival().Confirm(round, Bakery, Bakery.Location, Now);

        confirm.Should().Throw<DomainException>();
        round.Arrival.Should().BeNull();
    }

    private static GuessingRound SolvedRound(Guid secretPlaceId)
    {
        var round = new GuessingRound(Guid.NewGuid(), new SecretPlace(secretPlaceId, 0), Now.AddMinutes(-5));
        round.Guess(secretPlaceId, new RevealedHint(2, DistanceRing.Within300Meters), Now);
        return round;
    }
}
