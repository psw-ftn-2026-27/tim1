using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.LocationSearches;

public sealed record SearchArea
{
    public Coordinate Center { get; private init; }
    public double RadiusKm { get; private init; }

    private SearchArea()
    {
        Center = null!;
    }

    public SearchArea(double? centerLatitude, double? centerLongitude, double? radiusKm)
    {
        if (centerLatitude is null || centerLongitude is null)
        {
            throw new DomainException("A search area requires a center.");
        }
        if (radiusKm is null)
        {
            throw new DomainException("A search area requires a radius.");
        }
        if (radiusKm is not > 0)
        {
            throw new DomainException("The radius of a search area must be positive.");
        }

        Center = new Coordinate(centerLatitude.Value, centerLongitude.Value);
        RadiusKm = radiusKm.Value;
    }
}
