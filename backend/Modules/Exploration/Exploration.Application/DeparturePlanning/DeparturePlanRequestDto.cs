using Exploration.Domain.Tours;

namespace Exploration.Application.DeparturePlanning;

// Without a transport the plan uses walking, or the first transport the tour has measured.
// Without the number of people the plan does not check the room in the venues.
public sealed record DeparturePlanRequestDto(DateOnly Date, TimeOnly Departure, TransportMode? Transport, int? People = null);
