namespace Hospitality.Contracts;

/// <summary>
/// A venue as other modules see it: its ID, its owner, what to call it and where it is.
/// </summary>
public sealed record VenueInfoDto(
    Guid Id,
    Guid OwnerId,
    string Name,
    VenueType Type,
    string Address,
    double Latitude,
    double Longitude);
