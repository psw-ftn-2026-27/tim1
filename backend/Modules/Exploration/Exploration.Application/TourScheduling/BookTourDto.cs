using Exploration.Domain.Tours;

namespace Exploration.Application.TourScheduling;

// The local day and time in Serbia. Without a transport the tour is planned for walking, or for
// the first transport it has measured.
public sealed record BookTourDto(Guid TourId, DateOnly Date, TimeOnly Departure, TransportMode? Transport, int People);
