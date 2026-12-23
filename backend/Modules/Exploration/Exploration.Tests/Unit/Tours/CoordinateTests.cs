using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class CoordinateTests
{
    [Fact]
    public void Distance_between_two_points_one_degree_of_latitude_apart_is_about_111_kilometers()
    {
        var south = new Coordinate(45.0, 19.0);
        var north = new Coordinate(46.0, 19.0);

        var distance = south.DistanceTo(north);

        distance.Should().BeApproximately(111_194.93, 0.01);
    }
}
