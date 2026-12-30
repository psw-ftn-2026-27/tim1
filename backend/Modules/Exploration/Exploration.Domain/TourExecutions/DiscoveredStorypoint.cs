namespace Exploration.Domain.TourExecutions;

public sealed record DiscoveredStorypoint
{
    public Guid StorypointId { get; private init; }
    public DateTime DiscoveredAt { get; private init; }

    private DiscoveredStorypoint() { }

    public DiscoveredStorypoint(Guid storypointId, DateTime discoveredAt)
    {
        StorypointId = storypointId;
        DiscoveredAt = discoveredAt;
    }
}
