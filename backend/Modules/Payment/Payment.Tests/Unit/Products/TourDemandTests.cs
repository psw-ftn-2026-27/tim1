using FluentAssertions;
using Payment.Domain.Products;
using Xunit;

namespace Payment.Tests.Unit.Products;

public class TourDemandTests
{
    private static TourDemand CreateDemand(int everAdded, int purchasedFromWishlist) =>
        new(0, everAdded, purchasedFromWishlist, 0, 0, 0, 0, purchasedFromWishlist, 1000m, DateTime.UtcNow);

    [Fact]
    public void Tour_nobody_added_has_no_conversion()
    {
        var demand = CreateDemand(0, 0);

        var conversion = demand.Conversion();

        conversion.Should().BeNull();
    }

    [Fact]
    public void Conversion_is_the_share_of_the_tourists_who_added_the_tour_that_bought_it_from_the_list_in_percent()
    {
        var demand = CreateDemand(8, 2);

        var conversion = demand.Conversion();

        conversion.Should().Be(25m);
    }
}
