using FluentAssertions;
using Payment.Domain.Products;
using Xunit;

namespace Payment.Tests.Unit.Products;

public class CatalogPricesTests
{
    [Fact]
    public void Median_of_an_odd_number_of_tours_is_the_middle_price()
    {
        var catalog = new CatalogPrices([1200m, 900m, 1000m]);

        catalog.Median.Should().Be(1000m);
    }

    [Fact]
    public void Median_of_an_even_number_of_tours_is_the_average_of_the_two_middle_prices()
    {
        var catalog = new CatalogPrices([1500m, 900m, 1200m, 1000m]);

        catalog.Median.Should().Be(1100m);
    }
}
