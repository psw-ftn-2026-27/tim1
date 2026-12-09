using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;
using Shared.Domain;

namespace Games.Domain.PlayerExplorations;

/// <summary>
/// The challenges one player has discovered on the exploration map. Every time the player sets
/// a position, the published challenges within 500 m become discovered, and stay discovered.
/// </summary>
public sealed class PlayerExploration : AggregateRoot
{
    public const double DiscoveryRadiusMeters = 500;

    private readonly List<Discovery> _discoveries = [];

    public Guid PlayerId { get; private set; }
    public IReadOnlyList<Discovery> Discoveries => _discoveries.AsReadOnly();

    private PlayerExploration() { }

    public PlayerExploration(Guid playerId)
        : base(Guid.NewGuid())
    {
        PlayerId = playerId;
    }

    /// <summary>
    /// Records every published challenge within 500 m of the position that is not discovered
    /// yet. A challenge discovered earlier keeps its first discovery time.
    /// </summary>
    public void Discover(Location position, IEnumerable<ExplorableChallenge> publishedChallenges, DateTime discoveredAt)
    {
        var discovered = publishedChallenges
            .Where(challenge => !HasDiscovered(challenge.Id))
            .Where(challenge => position.DistanceTo(challenge.Location) <= DiscoveryRadiusMeters)
            .DistinctBy(challenge => challenge.Id)
            .Select(challenge => new Discovery(challenge.Id, challenge.Type, discoveredAt))
            .ToList();

        _discoveries.AddRange(discovered);
    }

    public bool HasDiscovered(Guid challengeId)
    {
        return _discoveries.Any(discovery => discovery.ChallengeId == challengeId);
    }

    /// <summary>Summarizes the discoveries; a discovered challenge counts as solved when its ID is among the solved ones.</summary>
    public ExplorationSummary Summarize(IReadOnlyCollection<Guid> solvedChallengeIds)
    {
        var discoveredByType = Enum.GetValues<ChallengeType>()
            .Select(type => new ChallengeTypeCount(type, _discoveries.Count(discovery => discovery.ChallengeType == type)))
            .ToList();
        var solvedCount = _discoveries.Count(discovery => solvedChallengeIds.Contains(discovery.ChallengeId));
        var solvedPercentage = _discoveries.Count == 0 ? 0 : 100.0 * solvedCount / _discoveries.Count;
        DateTime? lastDiscoveredAt = _discoveries.Count == 0 ? null : _discoveries.Max(discovery => discovery.DiscoveredAt);

        return new ExplorationSummary(discoveredByType, _discoveries.Count, solvedCount, solvedPercentage, lastDiscoveredAt);
    }
}
