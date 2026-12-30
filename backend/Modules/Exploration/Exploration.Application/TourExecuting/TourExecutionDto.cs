using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecuting;

public sealed record TourExecutionDto(
    Guid Id,
    Guid TourId,
    string TourName,
    TourExecutionStatus Status,
    DateTime? EndedAt,
    int? RequiredKeypointCountAtCompletion,
    CoordinateDto StartPosition,
    Guid? NextKeypointId,
    List<ExecutionKeypointDto> Keypoints);
