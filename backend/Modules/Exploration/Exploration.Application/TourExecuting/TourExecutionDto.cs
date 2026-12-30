using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecuting;

// DiscoveredStorypoints are in the order of discovery. Of the visible ones that are not discovered
// yet the tourist gets the location only, and nothing at all of the others.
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
    List<CoordinateDto> UndiscoveredStorypointLocations);
