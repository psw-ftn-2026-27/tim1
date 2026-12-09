namespace Exploration.Application.TourStatistics;

// AverageDurationSeconds is null when the tour has no completed session.
// DropOffKeypointId is null when no abandoned session reached any keypoint.
public sealed record TourStatisticsDto(
    Guid TourId,
    string TourName,
    int StartedCount,
    int CompletedCount,
    int AbandonedCount,
    double? AverageDurationSeconds,
    Guid? DropOffKeypointId,
    List<KeypointStatisticsDto> Keypoints);
