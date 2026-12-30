using Games.Domain.ExplorationAreas;
using Shared.Domain;

namespace Games.Application.ChallengeExploration;

/// <summary>An area's leaderboard, one page of it. An archived area's leaderboard is locked.</summary>
public sealed record AreaLeaderboardDto(
    Guid AreaId,
    string AreaName,
    ExplorationAreaStatus Status,
    int ChallengeCount,
    PageResult<AreaLeaderboardEntryDto> Entries);

/// <summary>
/// PlayerName comes from Identity and is empty when the account no longer exists;
/// IsCurrentPlayer marks the player who asks.
/// </summary>
public sealed record AreaLeaderboardEntryDto(
    int Rank,
    Guid PlayerId,
    string PlayerName,
    bool IsCurrentPlayer,
    int SolvedCount,
    DateTime ReachedAt,
    bool IsConqueror);
