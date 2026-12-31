namespace Exploration.Domain.TourExecutions;

// The keypoint is the one the leg leads to.
public sealed record RecordedLegStory
{
    public Guid KeypointId { get; private init; }
    public DateTime RecordedAt { get; private init; }

    private RecordedLegStory() { }

    public RecordedLegStory(Guid keypointId, DateTime recordedAt)
    {
        KeypointId = keypointId;
        RecordedAt = recordedAt;
    }
}
