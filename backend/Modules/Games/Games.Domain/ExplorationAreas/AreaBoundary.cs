using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.ExplorationAreas;

/// <summary>The circle of an exploration area: a center and a radius from 300 m to 3 km.</summary>
public sealed record AreaBoundary
{
    public const int MinRadiusMeters = 300;
    public const int MaxRadiusMeters = 3000;

    public Location Center { get; private init; }
    public int RadiusMeters { get; private init; }

    private AreaBoundary()
    {
        Center = null!;
    }

    public AreaBoundary(Location center, int radiusMeters)
    {
        if (radiusMeters is < MinRadiusMeters or > MaxRadiusMeters)
        {
            throw new DomainException($"An area requires a radius between {MinRadiusMeters} and {MaxRadiusMeters} m.");
        }

        Center = center;
        RadiusMeters = radiusMeters;
    }

    public bool Contains(Location location)
    {
        return Center.DistanceTo(location) <= RadiusMeters;
    }

    // Two circles that only touch do not overlap.
    public bool Overlaps(AreaBoundary other)
    {
        return Center.DistanceTo(other.Center) < RadiusMeters + other.RadiusMeters;
    }
}
