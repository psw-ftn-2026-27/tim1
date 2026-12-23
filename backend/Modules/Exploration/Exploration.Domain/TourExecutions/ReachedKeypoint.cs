namespace Exploration.Domain.TourExecutions;

public sealed record ReachedKeypoint
{
    public Guid KeypointId { get; private init; }
    public DateTime ReachedAt { get; private init; }

    private ReachedKeypoint() { }

    public ReachedKeypoint(Guid keypointId, DateTime reachedAt)
    {
        KeypointId = keypointId;
        ReachedAt = reachedAt;
    }
}
