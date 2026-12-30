namespace Hospitality.Contracts;

/// <summary>
/// A venue as other modules see it: its ID, what to call it and where it is.
/// </summary>
public sealed record VenueInfoDto(
    Guid Id,
    string Name,
    VenueType Type,
    string Address,
    double Latitude,
    double Longitude);
