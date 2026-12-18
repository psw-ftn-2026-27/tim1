using Games.Domain.LocationChallenges;

namespace Games.Domain.Compasses;

/// <summary>
/// Points from the explorer's position toward the nearest of the targets. It tells only one of
/// eight directions and a distance band, so the explorer gets an orientation without the exact
/// location. The exploration map points to undiscovered challenges with it, and a location
/// challenge attempt to its hidden points not yet found.
/// </summary>
public sealed class Compass
{
    public const double NearMeters = 1000;
    public const double MediumMeters = 3000;

    private const double DegreesPerDirection = 45;

    /// <summary>Returns null when there is no target left to point to.</summary>
    public CompassReading? PointTo(Location position, IEnumerable<Location> targets)
    {
        var nearest = targets.MinBy(position.DistanceTo);
        if (nearest is null)
        {
            return null;
        }

        return new CompassReading(DirectionTo(position, nearest), BandFor(position.DistanceTo(nearest)));
    }

    // The initial bearing of the great circle from one location to the other, rounded to the
    // nearest of the eight directions: 0° is north, 90° east, and each direction covers 45°.
    private static CompassDirection DirectionTo(Location from, Location to)
    {
        var fromLatitude = double.DegreesToRadians(from.Latitude);
        var toLatitude = double.DegreesToRadians(to.Latitude);
        var longitudeDelta = double.DegreesToRadians(to.Longitude - from.Longitude);

        var east = Math.Sin(longitudeDelta) * Math.Cos(toLatitude);
        var north = Math.Cos(fromLatitude) * Math.Sin(toLatitude)
            - Math.Sin(fromLatitude) * Math.Cos(toLatitude) * Math.Cos(longitudeDelta);
        var bearing = (double.RadiansToDegrees(Math.Atan2(east, north)) + 360) % 360;

        var index = (int)Math.Round(bearing / DegreesPerDirection) % 8;
        return (CompassDirection)index;
    }

    private static DistanceBand BandFor(double meters)
    {
        if (meters <= NearMeters)
        {
            return DistanceBand.Near;
        }

        return meters <= MediumMeters ? DistanceBand.Medium : DistanceBand.Far;
    }
}
