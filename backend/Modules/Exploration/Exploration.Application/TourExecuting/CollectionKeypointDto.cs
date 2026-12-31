namespace Exploration.Application.TourExecuting;

// LegStory is the story of the leg that leads to the keypoint, and is null unless the session has
// recorded it. Both lists of storypoints are in the order of discovery.
public sealed record CollectionKeypointDto(
    Guid Id,
    string Name,
    string? LegStory,
    List<DiscoveredStorypointDto> OnTheWayStorypoints,
    List<DiscoveredStorypointDto> AtKeypointStorypoints);
