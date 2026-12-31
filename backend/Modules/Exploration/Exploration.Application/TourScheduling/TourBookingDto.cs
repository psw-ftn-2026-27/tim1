using Exploration.Application.TourBookings;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourScheduling;

// Departure is in UTC. OffersSuggestion is true when a venue rejected the booking and the tourist
// has not declined the suggestion; Suggestion is then the departure to offer, or null when none fits.
public sealed record TourBookingDto(
    Guid Id,
    Guid TourId,
    string TourName,
    DateTime Departure,
    TransportMode Transport,
    int People,
    List<VenueNoticeDto> Notices,
    bool OffersSuggestion,
    SuggestedDepartureDto? Suggestion);
