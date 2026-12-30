namespace Games.Domain.ExplorationAreas;

/// <summary>
/// One player's progress in one area: how many of its challenges they have discovered and solved,
/// their status, and when they reached each status (null when not reached).
/// </summary>
public sealed record AreaProgress(
    int TotalCount,
    int DiscoveredCount,
    int SolvedCount,
    AreaProgressStatus Status,
    DateTime? StartedAt,
    DateTime? ExploredAt,
    DateTime? ConqueredAt);

public enum AreaProgressStatus
{
    Unexplored,
    Exploring,
    Explored,
    Conquered
}
