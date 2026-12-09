namespace Games.Domain.ExplorationAreas;

/// <summary>
/// One row of an area's leaderboard. ReachedAt is when the player solved their last counted
/// challenge, so when they reached their solved count.
/// </summary>
public sealed record AreaLeaderboardEntry(int Rank, Guid PlayerId, int SolvedCount, DateTime ReachedAt, bool IsConqueror);
