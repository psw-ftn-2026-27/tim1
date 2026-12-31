namespace Exploration.Application.TourBookings;

// Another departure, as the local day and time the tourist chooses when booking.
public sealed record SuggestedDepartureDto(DateOnly Date, TimeOnly Departure);
