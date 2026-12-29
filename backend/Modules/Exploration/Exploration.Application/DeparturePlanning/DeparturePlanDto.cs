using Exploration.Domain.Tours;

namespace Exploration.Application.DeparturePlanning;

public sealed record DeparturePlanDto(
    Guid TourId,
    string TourName,
    DateOnly Date,
    TimeOnly Departure,
    TransportMode Transport,
    List<TransportMode> MeasuredTransports,
    List<PlannedStopDto> Stops,
    int FinishMinute,
    int TotalWaitMinutes,
    int SkippedCount,
    DepartureWindowDto? Window,
    DateOnly? NextFullDay,
    TourAreaDto Area);
