using Exploration.Domain.Tours;

namespace Exploration.Application.DeparturePlanning;

// Without a transport the plan uses walking, or the first transport the tour has measured.
public sealed record DeparturePlanRequestDto(DateOnly Date, TimeOnly Departure, TransportMode? Transport);
