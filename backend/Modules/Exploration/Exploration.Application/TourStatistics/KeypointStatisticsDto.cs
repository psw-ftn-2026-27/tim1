using Exploration.Application.Tours;

namespace Exploration.Application.TourStatistics;

// ReachedPercentage is 0 to 100. AverageSecondsFromPrevious is null when no session reached
// both this keypoint and the previous one (for the first keypoint: no session reached it).
public sealed record KeypointStatisticsDto(
    Guid Id,
    string Name,
    CoordinateDto Location,
    int ReachedCount,
    double ReachedPercentage,
    double? AverageSecondsFromPrevious);
