using Shared.Domain.Exceptions;

namespace Hospitality.Domain;

public sealed record GeoLocation
{
    public double Latitude { get; private init; }
    public double Longitude { get; private init; }

    private GeoLocation() { }

    public GeoLocation(double latitude, double longitude)
    {
        if (latitude is not (>= -90 and <= 90))
        {
            throw new DomainException("A location requires a latitude between -90 and 90.");
        }
        if (longitude is not (>= -180 and <= 180))
        {
            throw new DomainException("A location requires a longitude between -180 and 180.");
        }

        Latitude = latitude;
        Longitude = longitude;
    }
}
