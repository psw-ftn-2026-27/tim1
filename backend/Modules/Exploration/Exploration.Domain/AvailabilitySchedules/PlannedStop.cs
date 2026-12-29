namespace Exploration.Domain.AvailabilitySchedules;

// One keypoint of a simulated visit. Times are minutes after midnight of the departure day.
public sealed record PlannedStop(
    Guid KeypointId,
    int Position,
    int ArrivalMinute,
    int WaitMinutes,
    int StayMinutes,
    StopStatus Status);
