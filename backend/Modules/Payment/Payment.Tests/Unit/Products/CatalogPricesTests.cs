using FluentAssertions;
using Payment.Domain.Products;
using Xunit;

namespace Payment.Tests.Unit.Products;

public class CatalogPricesTests
{
    [Fact]
    public void Average_is_the_sum_of_the_tour_prices_divided_by_their_number()
    {
        var catalog = new CatalogPrices([1500m, 900m, 1200m, 1000m]);

        catalog.Average.Should().Be(1150m);
    }

    [Fact]
    public void Empty_catalog_has_no_tours_and_an_average_of_zero()
    {
        var catalog = new CatalogPrices([]);

        catalog.TourCount.Should().Be(0);
        catalog.Average.Should().Be(0m);
    }
}
