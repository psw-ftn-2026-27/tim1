using Games.Application.LocationChallenges;
using Games.Domain.ExplorationAreas;

namespace Games.Application.ExplorationAreas;

public sealed record ExplorationAreaDto(
    Guid Id,
    string Name,
    string Description,
    LocationDto Center,
    int RadiusMeters,
    ExplorationAreaStatus Status,
    DateTime? ArchivedAt,
    IReadOnlyList<Guid> ArchivedChallengeIds);
