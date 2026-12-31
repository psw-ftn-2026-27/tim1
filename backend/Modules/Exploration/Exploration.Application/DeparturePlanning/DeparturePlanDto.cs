using Exploration.Application.TourBookings;
using Exploration.Domain.Tours;

namespace Exploration.Application.DeparturePlanning;

// The suggestion is filled only when the number of people was given and a venue has no room.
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
    TourAreaDto Area,
    List<VenueStopDto> VenueStops,
    SuggestedDepartureDto? Suggestion,
    bool IsBuyer);
