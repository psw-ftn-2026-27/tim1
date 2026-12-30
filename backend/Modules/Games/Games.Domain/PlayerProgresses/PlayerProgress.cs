using Shared.Domain;

namespace Games.Domain.PlayerProgresses;

public sealed class PlayerProgress : AggregateRoot
{
    private readonly List<TourReward> _tourRewards = [];

    public Guid PlayerId { get; private set; }
    public IReadOnlyList<TourReward> TourRewards => _tourRewards.AsReadOnly();

    private PlayerProgress() { }

    public PlayerProgress(Guid playerId) : base(Guid.NewGuid())
    {
        PlayerId = playerId;
    }

    public TourReward AwardTourReward(Guid tourId, Guid firstCompletedSessionId, int? requiredKeypointCount)
    {
        var existing = _tourRewards.SingleOrDefault(reward => reward.TourId == tourId);
        if (existing is not null)
        {
            return existing;
        }

        var reward = new TourReward(tourId, firstCompletedSessionId, requiredKeypointCount);
        _tourRewards.Add(reward);
        return reward;
    }
}
