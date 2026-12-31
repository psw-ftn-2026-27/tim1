using FluentAssertions;
using Games.Domain.FoodPlaces;
using Games.Domain.LocationChallenges;
using Games.Domain.GuessingRounds;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GuessingRounds;

public sealed class SecretPlaceSelectionTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid PlayerId = Guid.NewGuid();

    [Fact]
    public void Place_that_never_was_the_secret_comes_before_the_others()
    {
        var places = Places(SecretPlaceSelection.MinPlaceCount);
        var earlierRounds = places.SkipLast(1).Select((place, index) => Round(place, daysAgo: index + 1)).ToList();

        var secret = Choose(places, earlierRounds);

        secret.FoodPlaceId.Should().Be(places[^1].Id);
        secret.Frame.Should().Be(0);
    }

    [Fact]
    public void Place_that_was_the_secret_longest_ago_returns_with_the_next_frame()
    {
        var places = Places(SecretPlaceSelection.MinPlaceCount);
        var earlierRounds = places.Select((place, index) => Round(place, daysAgo: index + 1)).ToList();

        var secret = Choose(places, earlierRounds);

        secret.FoodPlaceId.Should().Be(places[^1].Id);
        secret.Frame.Should().Be(1);
    }

    [Fact]
    public void Kind_of_the_last_secret_does_not_repeat()
    {
        var bakeries = Places(SecretPlaceSelection.MinPlaceCount);
        var cafe = Place(KitchenKind.Cafe);
        var earlierRounds = new[] { Round(cafe, daysAgo: 9), Round(bakeries[0], daysAgo: 1) };

        var secret = Choose([.. bakeries, cafe], earlierRounds);

        secret.FoodPlaceId.Should().Be(cafe.Id);
    }

    [Fact]
    public void Players_who_start_on_the_same_day_get_different_places()
    {
        var places = Places(SecretPlaceSelection.MinPlaceCount);
        var random = new Random(1);

        var secrets = Enumerable.Range(0, 100)
            .Select(_ => new SecretPlaceSelection().Choose(places, [], random).FoodPlaceId)
            .ToList();

        secrets.Distinct().Should().BeEquivalentTo(places.Select(place => place.Id));
    }

    [Fact]
    public void Secret_restaurant_requires_enough_places()
    {
        var choose = () => Choose(Places(SecretPlaceSelection.MinPlaceCount - 1), []);

        choose.Should().Throw<DomainException>();
    }

    private static SecretPlace Choose(IReadOnlyList<FoodPlace> places, IReadOnlyList<GuessingRound> earlierRounds)
    {
        return new SecretPlaceSelection().Choose(places, earlierRounds, new Random(1));
    }

    private static GuessingRound Round(FoodPlace place, int daysAgo)
    {
        return new GuessingRound(PlayerId, new SecretPlace(place.Id, 0), Now.AddDays(-daysAgo));
    }

    private static List<FoodPlace> Places(int count)
    {
        return Enumerable.Range(0, count).Select(_ => Place(KitchenKind.Bakery)).ToList();
    }

    private static FoodPlace Place(KitchenKind kind)
    {
        return new FoodPlace("Mesto", new Location(45.2551, 19.8451), kind, "Jelo", "Opis jela.",
            [DishLabel.Hot, DishLabel.Fried], Guid.NewGuid());
    }
}
