using Hospitality.Domain;

namespace Hospitality.Application.Venues;

public sealed record VenueDto(
    Guid Id,
    string Name,
    VenueType Type,
    string Address,
    double Latitude,
    double Longitude,
    string Phone);
