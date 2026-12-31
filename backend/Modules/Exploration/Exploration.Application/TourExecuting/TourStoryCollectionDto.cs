namespace Exploration.Application.TourExecuting;

// What the tourist found on the tour in all their ended sessions together. LastCompletedExecutionId
// leads to the reward and is null when the tourist has only abandoned the tour.
public sealed record TourStoryCollectionDto(
    string TourName,
    Guid? LastCompletedExecutionId,
    int DiscoveredStorypointCount,
    int StorypointCount,
    List<CollectionKeypointDto> Keypoints);
