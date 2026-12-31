using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecuting;

// What the tourist had found on the tour by the end of one session; Status is how that session ended.
// Keypoints are in the author's order and only those with at least one recorded story. Of the
// undiscovered storypoints the tourist gets nothing but their share in StorypointCount.
public sealed record StoryCollectionDto(
    string TourName,
    TourExecutionStatus Status,
    int DiscoveredStorypointCount,
    int StorypointCount,
    List<CollectionKeypointDto> Keypoints);
