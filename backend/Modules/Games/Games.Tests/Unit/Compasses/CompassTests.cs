using FluentAssertions;
using Games.Domain.Compasses;
using Games.Domain.LocationChallenges;
using Xunit;

namespace Games.Tests.Unit.Compasses;

public sealed class CompassTests
{
    private static readonly Location Position = new(45.0, 20.0);

    // About 1.1 km to each side; at this latitude 0.01414° of longitude is as long as 0.01° of latitude.
    [Theory]
    [InlineData(45.01, 20.0, CompassDirection.North)]
    [InlineData(45.01, 20.01414, CompassDirection.NorthEast)]
    [InlineData(45.0, 20.01414, CompassDirection.East)]
    [InlineData(44.99, 20.01414, CompassDirection.SouthEast)]
    [InlineData(44.99, 20.0, CompassDirection.South)]
    [InlineData(44.99, 19.98586, CompassDirection.SouthWest)]
    [InlineData(45.0, 19.98586, CompassDirection.West)]
    [InlineData(45.01, 19.98586, CompassDirection.NorthWest)]
    public void Compass_points_toward_the_target_in_one_of_eight_directions(
        double latitude, double longitude, CompassDirection expected)
    {
        var reading = new Compass().PointTo(Position, [new Location(latitude, longitude)]);

        reading!.Direction.Should().Be(expected);
    }

    // One degree of latitude is about 111.2 km.
    [Theory]
    [InlineData(900, DistanceBand.Near)]
    [InlineData(1100, DistanceBand.Medium)]
    [InlineData(2900, DistanceBand.Medium)]
    [InlineData(3100, DistanceBand.Far)]
    public void Compass_tells_how_far_the_target_is_only_as_a_band(double meters, DistanceBand expected)
    {
        var target = new Location(Position.Latitude + meters / 111_195, Position.Longitude);

        var reading = new Compass().PointTo(Position, [target]);

        reading!.Band.Should().Be(expected);
    }

    [Fact]
    public void Compass_points_toward_the_nearest_of_the_targets()
    {
        var farNorth = new Location(45.05, 20.0);
        var nearWest = new Location(45.0, 19.995);

        var reading = new Compass().PointTo(Position, [farNorth, nearWest]);

        reading.Should().Be(new CompassReading(CompassDirection.West, DistanceBand.Near));
    }

    [Fact]
    public void Compass_without_targets_points_nowhere()
    {
        var reading = new Compass().PointTo(Position, []);

        reading.Should().BeNull();
    }
}
