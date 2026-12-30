namespace Games.Application.GastroChallengeEntries;

/// <summary>
/// The venue owner's view of a challenge. Without an entry, Obstacle says why entering is not
/// possible and is null when it is. The venue's name and address are null when there is no venue.
/// </summary>
public sealed record MyEntryDto(
    string? VenueName,
    string? VenueAddress,
    EnteredDishDto? Entry,
    MyEntryObstacle? Obstacle);

public sealed record EnteredDishDto(
    string DishName,
    string Description,
    decimal Price,
    Guid ImageId,
    bool CanBeChanged);
