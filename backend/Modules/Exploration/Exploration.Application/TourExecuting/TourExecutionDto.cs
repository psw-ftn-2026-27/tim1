using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecuting;

// DiscoveredStorypoints are in the order of discovery. EarlierStorypoints are those the tourist found
// only in their ended sessions of the tour; an active session shows them from the start. Of the other
// visible ones the tourist gets the location only, and nothing at all of the rest.
public sealed record TourExecutionDto(
    Guid Id,
    Guid TourId,
    string TourName,
    TourExecutionStatus Status,
    DateTime? EndedAt,
    int? RequiredKeypointCountAtCompletion,
    CoordinateDto StartPosition,
    Guid? NextKeypointId,
    List<ExecutionKeypointDto> Keypoints,
    List<DiscoveredStorypointDto> DiscoveredStorypoints,
    List<DiscoveredStorypointDto> EarlierStorypoints,
    List<CoordinateDto> UndiscoveredStorypointLocations);
