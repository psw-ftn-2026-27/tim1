namespace Exploration.Application.KeypointAvailabilityEditing;

public sealed record AvailabilityDto(
    bool AlwaysOpen,
    int StayMinutes,
    List<OpeningIntervalDto> WeeklyHours,
    List<AvailabilityExceptionDto> Exceptions);
