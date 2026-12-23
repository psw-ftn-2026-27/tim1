using Exploration.Domain.LocationSearches;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.LocationSearches;

public class SearchAreaTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Search_area_with_a_radius_that_is_not_positive_cannot_be_created(double radiusKm)
    {
        var creation = () => new SearchArea(45.25, 19.83, radiusKm);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null, 19.83, 5.0)]
    [InlineData(45.25, null, 5.0)]
    [InlineData(null, null, 5.0)]
    [InlineData(45.25, 19.83, null)]
    public void Search_area_without_a_center_or_without_a_radius_cannot_be_created(double? latitude, double? longitude, double? radiusKm)
    {
        var creation = () => new SearchArea(latitude, longitude, radiusKm);

        creation.Should().Throw<DomainException>();
    }
}
