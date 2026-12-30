using Games.Domain.ChallengeCompletions;
using Shared.Domain;

namespace Games.Domain.PlayerExplorations;

/// <summary>One challenge a player has discovered, and when. A discovery is never undone.</summary>
public sealed class Discovery : Entity
{
    public Guid ChallengeId { get; private set; }
    public ChallengeType ChallengeType { get; private set; }
    public DateTime DiscoveredAt { get; private set; }

    private Discovery() { }

    internal Discovery(Guid challengeId, ChallengeType challengeType, DateTime discoveredAt)
        : base(Guid.NewGuid())
    {
        ChallengeId = challengeId;
        ChallengeType = challengeType;
        DiscoveredAt = discoveredAt;
    }
}
