using Games.Domain.ChallengeCompletions;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// Ranks the players of an area by how many of its challenges they have solved. With an equal
/// count, the player who reached it earlier is ahead. The first player to solve every challenge
/// is the area's conqueror. An archived area counts only the challenges solved before it was
/// archived, so its leaderboard no longer changes.
/// </summary>
public sealed class AreaLeaderboardCalculator
{
    public IReadOnlyList<AreaLeaderboardEntry> Rank(
        IReadOnlyCollection<Guid> areaChallengeIds,
        IEnumerable<ChallengeCompletion> completions,
        DateTime? archivedAt)
    {
        var players = completions
            .Where(completion => areaChallengeIds.Contains(completion.ChallengeId))
            .Where(completion => archivedAt is null || completion.CompletedAt < archivedAt)
            .GroupBy(completion => completion.PlayerId)
            .Select(solved => new
            {
                PlayerId = solved.Key,
                SolvedCount = solved.Count(),
                ReachedAt = solved.Max(completion => completion.CompletedAt)
            })
            .OrderByDescending(player => player.SolvedCount)
            .ThenBy(player => player.ReachedAt)
            .ThenBy(player => player.PlayerId)
            .ToList();

        var conqueror = players
            .Where(player => areaChallengeIds.Count > 0 && player.SolvedCount == areaChallengeIds.Count)
            .MinBy(player => player.ReachedAt);

        return players
            .Select((player, index) => new AreaLeaderboardEntry(
                index + 1, player.PlayerId, player.SolvedCount, player.ReachedAt, player.PlayerId == conqueror?.PlayerId))
            .ToList();
    }
}
