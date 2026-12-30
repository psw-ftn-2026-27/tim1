using Games.Application.LocationChallenges;

namespace Games.Application.GastroChallengeManagement;

public sealed record PublishGastroChallengeDto(
    string Name,
    string Dish,
    string City,
    DateTime EndsAt,
    LocationDto Center,
    int RadiusMeters);
