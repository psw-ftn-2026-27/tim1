namespace Hospitality.Contracts;

/// <summary>
/// A venue as other modules see it: its ID, its owner, what to call it, where it is and how many
/// tour guests it takes per hour. HourlyCapacity is null when the owner has not entered it and
/// zero when the venue currently takes no tour guests.
/// </summary>
public sealed record VenueInfoDto(
    Guid Id,
    Guid OwnerId,
    string Name,
    VenueType Type,
    string Address,
    double Latitude,
    double Longitude,
    int? HourlyCapacity);
