using Exploration.Application.Tours;

namespace Exploration.Application.TourExecuting;

// Secret is null unless the tourist has reached the keypoint in this session.
public sealed record ExecutionKeypointDto(
    Guid Id,
    string Name,
    string Description,
    Guid ImageId,
    CoordinateDto Location,
    bool Reached,
    string? Secret);
