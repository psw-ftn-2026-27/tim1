using Games.Domain.ChallengeCompletions;
using Games.Domain.PlayerExplorations;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// Works out a player's status in an area from their discoveries and solved challenges. An area is
/// unexplored until the player discovers or solves one of its challenges, explored once every
/// challenge is discovered, and conquered once every challenge is solved. The rule needs the
/// player's exploration and their challenge completions, so it lives here rather than in either.
/// </summary>
public sealed class AreaProgressCalculator
{
    public AreaProgress Calculate(
        IReadOnlyCollection<Guid> areaChallengeIds,
        PlayerExploration exploration,
        IEnumerable<ChallengeCompletion> completions)
    {
        var discoveries = exploration.Discoveries
            .Where(discovery => areaChallengeIds.Contains(discovery.ChallengeId))
            .ToList();
        var solved = completions
            .Where(completion => completion.PlayerId == exploration.PlayerId)
            .Where(completion => areaChallengeIds.Contains(completion.ChallengeId))
            .ToList();
        var total = areaChallengeIds.Count;

        var activityTimes = discoveries.Select(discovery => discovery.DiscoveredAt)
            .Concat(solved.Select(completion => completion.CompletedAt))
            .ToList();
        DateTime? startedAt = activityTimes.Count == 0 ? null : activityTimes.Min();
        // An area is explored when its last challenge is discovered, and conquered when the last one is solved.
        DateTime? exploredAt = total > 0 && discoveries.Count == total
            ? discoveries.Max(discovery => discovery.DiscoveredAt)
            : null;
        DateTime? conqueredAt = total > 0 && solved.Count == total
            ? solved.Max(completion => completion.CompletedAt)
            : null;

        return new AreaProgress(
            total, discoveries.Count, solved.Count, StatusFor(startedAt, exploredAt, conqueredAt),
            startedAt, exploredAt, conqueredAt);
    }

    private static AreaProgressStatus StatusFor(DateTime? startedAt, DateTime? exploredAt, DateTime? conqueredAt)
    {
        if (conqueredAt is not null)
        {
            return AreaProgressStatus.Conquered;
        }
        if (exploredAt is not null)
        {
            return AreaProgressStatus.Explored;
        }

        return startedAt is not null ? AreaProgressStatus.Exploring : AreaProgressStatus.Unexplored;
    }
}
