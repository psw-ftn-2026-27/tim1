using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

// The best departures are empty when every keypoint of the tour is always open.
public sealed record TourSummaryDto(TransportMode Transport, int EstimatedMinutes, List<WeekdayRunDto> BestDepartures);
