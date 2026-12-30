using FluentAssertions;
using Games.Domain.GastroChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class DishOfferTests
{
    [Theory]
    [InlineData("", "Sa domaćim sirom", 250)]
    [InlineData("Burek", " ", 250)]
    [InlineData("Burek", "Sa domaćim sirom", 0)]
    [InlineData("Burek", "Sa domaćim sirom", -1)]
    public void Dish_without_a_name_a_description_or_a_price_above_zero_is_not_offered(
        string name, string description, int price)
    {
        var creation = () => new DishOffer(name, description, price);

        creation.Should().Throw<DomainException>();
    }
}
