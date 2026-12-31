using Exploration.Application.Tours;

namespace Exploration.Application.TourExecuting;

// Secret is null unless the tourist has reached the keypoint in this session. LegStory is the story
// of the leg that leads to the keypoint, and is null until the session has recorded it.
public sealed record ExecutionKeypointDto(
    Guid Id,
    string Name,
    string Description,
    Guid ImageId,
    CoordinateDto Location,
    bool Reached,
    string? Secret,
    string? LegStory);
