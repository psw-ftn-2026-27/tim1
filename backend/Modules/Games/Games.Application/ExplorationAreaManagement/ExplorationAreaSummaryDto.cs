using Games.Domain.ExplorationAreas;

namespace Games.Application.ExplorationAreaManagement;

/// <summary>An area in the administrator's list. ChallengeCount counts the published challenges inside its circle now.</summary>
public sealed record ExplorationAreaSummaryDto(
    Guid Id,
    string Name,
    ExplorationAreaStatus Status,
    int RadiusMeters,
    int ChallengeCount);
