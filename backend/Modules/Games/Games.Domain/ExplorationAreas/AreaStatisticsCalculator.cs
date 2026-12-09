using Games.Domain.ChallengeCompletions;
using Games.Domain.PlayerExplorations;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// Sums up how players explore an area: its challenges per type, how many players discovered
/// at least one of them, the share of players who conquered the area among those who started
/// it, the average time from discovering a challenge to solving it, and the challenge that
/// players discover most but solve least.
/// </summary>
public sealed class AreaStatisticsCalculator
{
    public AreaStatistics Calculate(
        IReadOnlyList<ExplorableChallenge> areaChallenges,
        IEnumerable<PlayerExploration> explorations,
        IEnumerable<ChallengeCompletion> completions)
    {
        var areaChallengeIds = areaChallenges.Select(challenge => challenge.Id).ToHashSet();
        var discoveries = explorations
            .SelectMany(exploration => exploration.Discoveries
                .Where(discovery => areaChallengeIds.Contains(discovery.ChallengeId))
                .Select(discovery => new AreaDiscovery(exploration.PlayerId, discovery.ChallengeId, discovery.DiscoveredAt)))
            .ToList();
        var solved = completions
            .Where(completion => areaChallengeIds.Contains(completion.ChallengeId))
            .ToList();

        var challengesByType = Enum.GetValues<ChallengeType>()
            .Select(type => new ChallengeTypeCount(type, areaChallenges.Count(challenge => challenge.Type == type)))
            .ToList();
        var discoveringPlayerCount = discoveries.Select(discovery => discovery.PlayerId).Distinct().Count();

        return new AreaStatistics(
            challengesByType,
            discoveringPlayerCount,
            ConqueredPercentage(areaChallengeIds.Count, discoveries, solved),
            AverageTimeToSolve(discoveries, solved),
            MostDiscoveredLeastSolved(areaChallenges, discoveries, solved));
    }

    // A player has started the area once they discovered or solved one of its challenges.
    private static double? ConqueredPercentage(int total, List<AreaDiscovery> discoveries, List<ChallengeCompletion> solved)
    {
        var startedCount = discoveries.Select(discovery => discovery.PlayerId)
            .Concat(solved.Select(completion => completion.PlayerId))
            .Distinct()
            .Count();
        if (startedCount == 0)
        {
            return null;
        }

        var conqueredCount = total == 0
            ? 0
            : solved.GroupBy(completion => completion.PlayerId).Count(player => player.Count() == total);
        return 100.0 * conqueredCount / startedCount;
    }

    // Only challenges solved after they were discovered count: a quiz solved from the quiz list
    // and discovered on the map later says nothing about the time to solve it.
    private static TimeSpan? AverageTimeToSolve(List<AreaDiscovery> discoveries, List<ChallengeCompletion> solved)
    {
        var times = discoveries
            .Join(
                solved,
                discovery => (discovery.PlayerId, discovery.ChallengeId),
                completion => (completion.PlayerId, completion.ChallengeId),
                (discovery, completion) => completion.CompletedAt - discovery.DiscoveredAt)
            .Where(time => time >= TimeSpan.Zero)
            .ToList();

        return times.Count == 0 ? null : TimeSpan.FromTicks((long)times.Average(time => time.Ticks));
    }

    // The challenge with the most players who discovered it but have not solved it. With an equal
    // gap, the one discovered by more players comes first; the ID only keeps the choice stable.
    private static ChallengeSolveRate? MostDiscoveredLeastSolved(
        IReadOnlyList<ExplorableChallenge> areaChallenges,
        List<AreaDiscovery> discoveries,
        List<ChallengeCompletion> solved)
    {
        return areaChallenges
            .Select(challenge =>
            {
                var discoverers = discoveries
                    .Where(discovery => discovery.ChallengeId == challenge.Id)
                    .Select(discovery => discovery.PlayerId)
                    .ToList();
                var solvedCount = discoverers.Count(playerId => solved.Any(completion =>
                    completion.PlayerId == playerId && completion.ChallengeId == challenge.Id));
                return new ChallengeSolveRate(challenge.Id, discoverers.Count, solvedCount);
            })
            .Where(rate => rate.DiscoveredCount > 0)
            .OrderByDescending(rate => rate.DiscoveredCount - rate.SolvedCount)
            .ThenByDescending(rate => rate.DiscoveredCount)
            .ThenBy(rate => rate.ChallengeId)
            .FirstOrDefault();
    }

    private sealed record AreaDiscovery(Guid PlayerId, Guid ChallengeId, DateTime DiscoveredAt);
}
