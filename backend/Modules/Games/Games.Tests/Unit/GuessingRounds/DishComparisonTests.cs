using FluentAssertions;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;
using Games.Domain.LocationChallenges;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class DishComparisonTests
{
    private static readonly Location City = new(45.2551, 19.8451);

    [Fact]
    public void Comparison_counts_the_labels_that_both_dishes_have()
    {
        var guessed = Place(City, DishLabel.Hot, DishLabel.Fried, DishLabel.ForSharing);
        var secret = Place(City, DishLabel.Hot, DishLabel.ForSharing, DishLabel.Sweet);

        var hint = new DishComparison().Compare(guessed, secret);

        hint.SharedLabelCount.Should().Be(2);
    }

    // One hundredth of a degree of latitude is about 1112 m.
    [Theory]
    [InlineData(0.0026, DistanceRing.Within300Meters)]
    [InlineData(0.0028, DistanceRing.Within1Kilometer)]
    [InlineData(0.0092, DistanceRing.Within3Kilometers)]
    [InlineData(0.0272, DistanceRing.Farther)]
    public void Ring_tells_only_roughly_how_far_the_secret_is(double latitudeDelta, DistanceRing expectedRing)
    {
        var guessed = Place(City, DishLabel.Hot, DishLabel.Fried);
        var secret = Place(new Location(City.Latitude + latitudeDelta, City.Longitude), DishLabel.Cold, DishLabel.Sweet);

        var hint = new DishComparison().Compare(guessed, secret);

        hint.Ring.Should().Be(expectedRing);
    }

    private static FoodPlace Place(Location location, params DishLabel[] labels)
    {
        return new FoodPlace("Mesto", location, KitchenKind.Grill, "Jelo", "Opis jela.", labels, Guid.NewGuid());
    }
}
