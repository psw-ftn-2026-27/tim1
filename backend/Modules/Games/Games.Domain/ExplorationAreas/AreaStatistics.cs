using Games.Domain.ChallengeCompletions;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// The administrator's view of an area. ConqueredPercentage is null when no player has started
/// the area, AverageTimeToSolve when no player has solved a challenge after discovering it, and
/// MostDiscoveredLeastSolved when no challenge of the area has been discovered.
/// </summary>
public sealed record AreaStatistics(
    IReadOnlyList<ChallengeTypeCount> ChallengesByType,
    int DiscoveringPlayerCount,
    double? ConqueredPercentage,
    TimeSpan? AverageTimeToSolve,
    ChallengeSolveRate? MostDiscoveredLeastSolved);

/// <summary>How many players discovered a challenge, and how many of them have solved it.</summary>
public sealed record ChallengeSolveRate(Guid ChallengeId, int DiscoveredCount, int SolvedCount);
