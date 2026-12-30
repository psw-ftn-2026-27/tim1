using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>The circle in which a gastro challenge takes place: a center and a radius from 500 m to 15 km.</summary>
public sealed record ChallengeArea
{
    public const int MinRadiusMeters = 500;
    public const int MaxRadiusMeters = 15000;

    public Location Center { get; private init; }
    public int RadiusMeters { get; private init; }

    private ChallengeArea()
    {
        Center = null!;
    }

    public ChallengeArea(Location center, int radiusMeters)
    {
        if (radiusMeters is < MinRadiusMeters or > MaxRadiusMeters)
        {
            throw new DomainException($"Poluprečnik područja mora da bude od {MinRadiusMeters} do {MaxRadiusMeters} metara.");
        }

        Center = center;
        RadiusMeters = radiusMeters;
    }

    public bool Contains(Location location)
    {
        return Center.DistanceTo(location) <= RadiusMeters;
    }
}
