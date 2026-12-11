using Games.Domain.ChallengeCompletions;

namespace Games.Domain.PlayerExplorations;

/// <summary>
/// What a player has discovered so far: how many challenges of each type, how many of those
/// they have solved (also as a percentage of the discovered ones) and when they last discovered one.
/// </summary>
public sealed record ExplorationSummary(
    IReadOnlyList<ChallengeTypeCount> DiscoveredByType,
    int DiscoveredCount,
    int SolvedCount,
    double SolvedPercentage,
    DateTime? LastDiscoveredAt);
