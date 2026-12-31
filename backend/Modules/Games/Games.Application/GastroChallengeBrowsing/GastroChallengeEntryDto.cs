using Games.Application.LocationChallenges;

namespace Games.Application.GastroChallengeBrowsing;

public sealed record GastroChallengeEntryDto(
    Guid Id,
    string DishName,
    string Description,
    decimal Price,
    Guid ImageId,
    string VenueName,
    string VenueAddress,
    LocationDto VenueLocation);
