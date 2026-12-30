using Games.Application.LocationChallenges;
using Games.Domain.ExplorationAreas;

namespace Games.Application.ChallengeExploration;

/// <summary>A published area with the player's progress; a time is null until the player reaches that status.</summary>
public sealed record AreaProgressDto(
    Guid AreaId,
    string Name,
    string Description,
    LocationDto Center,
    int RadiusMeters,
    int TotalCount,
    int DiscoveredCount,
    int SolvedCount,
    AreaProgressStatus Status,
    DateTime? StartedAt,
    DateTime? ExploredAt,
    DateTime? ConqueredAt);
