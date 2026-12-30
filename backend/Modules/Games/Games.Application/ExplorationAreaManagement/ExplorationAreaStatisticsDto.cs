using Games.Application.ExplorableChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;

namespace Games.Application.ExplorationAreaManagement;

/// <summary>
/// ConqueredPercentage is null when no player has started the area, AverageMinutesToSolve when no
/// player has solved a challenge after discovering it, and MostDiscoveredLeastSolved when no
/// challenge of the area has been discovered.
/// </summary>
public sealed record ExplorationAreaStatisticsDto(
    Guid AreaId,
    string AreaName,
    ExplorationAreaStatus Status,
    int ChallengeCount,
    IReadOnlyList<ChallengeTypeCountDto> ChallengesByType,
    int DiscoveringPlayerCount,
    double? ConqueredPercentage,
    double? AverageMinutesToSolve,
    ChallengeSolveRateDto? MostDiscoveredLeastSolved);

/// <summary>SolvedCount counts the players who solved the challenge among the DiscoveredCount who discovered it.</summary>
public sealed record ChallengeSolveRateDto(
    Guid ChallengeId,
    string Name,
    ChallengeType Type,
    int DiscoveredCount,
    int SolvedCount);
