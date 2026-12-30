using FluentAssertions;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.ExplorationAreas;

public sealed class AreaBoundaryTests
{
    private static readonly Location Center = new(45.2551, 19.8451);

    [Theory]
    [InlineData(299)]
    [InlineData(3001)]
    public void Area_with_a_radius_outside_300_m_to_3_km_is_not_created(int radiusMeters)
    {
        var creation = () => new AreaBoundary(Center, radiusMeters);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(300)]
    [InlineData(3000)]
    public void Area_with_a_radius_on_the_edges_of_the_range_is_created(int radiusMeters)
    {
        var boundary = new AreaBoundary(Center, radiusMeters);

        boundary.RadiusMeters.Should().Be(radiusMeters);
    }

    // 0.0045° of latitude is about 500 m, 0.0054° about 600 m.
    [Theory]
    [InlineData(0.0045, true)]
    [InlineData(0.0054, false)]
    public void Area_contains_the_locations_inside_its_circle(double latitudeOffset, bool expected)
    {
        var boundary = new AreaBoundary(Center, 550);

        var contains = boundary.Contains(new Location(Center.Latitude + latitudeOffset, Center.Longitude));

        contains.Should().Be(expected);
    }

    // The centers are about 1 km apart.
    [Theory]
    [InlineData(600, 500, true)]
    [InlineData(500, 400, false)]
    public void Areas_overlap_when_their_centers_are_closer_than_their_radii_together(
        int radiusMeters, int otherRadiusMeters, bool expected)
    {
        var boundary = new AreaBoundary(Center, radiusMeters);
        var other = new AreaBoundary(new Location(Center.Latitude + 0.009, Center.Longitude), otherRadiusMeters);

        var overlaps = boundary.Overlaps(other);

        overlaps.Should().Be(expected);
    }
}
