using Exploration.Domain.AvailabilitySchedules;

namespace Exploration.Application.DeparturePlanning;

// Times are minutes after midnight of the departure day. The name is null for a keypoint the
// user may not see yet; the client shows it by its position.
public sealed record PlannedStopDto(
    int Position,
    string? Name,
    int ArrivalMinute,
    int WaitMinutes,
    int StayMinutes,
    StopStatus Status,
    List<OpenPeriodDto> OpenPeriods);
