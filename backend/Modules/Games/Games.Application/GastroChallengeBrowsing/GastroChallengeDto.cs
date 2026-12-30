using Games.Application.LocationChallenges;

namespace Games.Application.GastroChallengeBrowsing;

public sealed record GastroChallengeDto(
    string Name,
    string Dish,
    string City,
    DateTime StartsAt,
    DateTime EndsAt,
    LocationDto Center,
    int RadiusMeters,
    bool IsOngoing);
