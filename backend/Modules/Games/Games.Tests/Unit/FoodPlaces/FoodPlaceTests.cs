using FluentAssertions;
using Games.Domain.FoodPlaces;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.FoodPlaces;

public sealed class FoodPlaceTests
{
    [Fact]
    public void Food_place_keeps_the_labels_of_its_dish()
    {
        var place = Create(labels: [DishLabel.Hot, DishLabel.FromTheOven]);

        place.Labels.Should().Equal(DishLabel.Hot, DishLabel.FromTheOven);
    }

    [Theory]
    [InlineData("", "Burek sa sirom", "Hrskav, sa mladim sirom.")]
    [InlineData("Pekara Kod mosta", " ", "Hrskav, sa mladim sirom.")]
    [InlineData("Pekara Kod mosta", "Burek sa sirom", "")]
    public void Food_place_requires_a_name_and_a_described_dish(string name, string dishName, string dishDescription)
    {
        var create = () => Create(name, dishName, dishDescription);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(DishLabel.Hot)]
    [InlineData(DishLabel.Hot, DishLabel.Hot)]
    [InlineData(DishLabel.Hot, DishLabel.Sweet, DishLabel.Fried, DishLabel.ForSharing)]
    public void Dish_requires_two_or_three_different_labels(params DishLabel[] labels)
    {
        var create = () => Create(labels: labels);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Food_place_requires_a_photo()
    {
        var create = () => new FoodPlace("Pekara Kod mosta", new Location(45.2551, 19.8451), KitchenKind.Bakery,
            "Burek sa sirom", "Hrskav, sa mladim sirom.", [DishLabel.Hot, DishLabel.FromTheOven], Guid.Empty);

        create.Should().Throw<DomainException>();
    }

    private static FoodPlace Create(
        string name = "Pekara Kod mosta",
        string dishName = "Burek sa sirom",
        string dishDescription = "Hrskav, sa mladim sirom.",
        params DishLabel[] labels)
    {
        return new FoodPlace(name, new Location(45.2551, 19.8451), KitchenKind.Bakery, dishName, dishDescription,
            labels.Length == 0 ? [DishLabel.Hot, DishLabel.FromTheOven] : labels, Guid.NewGuid());
    }
}
