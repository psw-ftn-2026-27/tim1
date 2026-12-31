namespace Exploration.Domain.TourBookings;

// What other modules know about a venue: its hourly capacity from Hospitality (null when the owner
// has not entered it) and whether its owner is premium from Payment.
public sealed record VenueFacts(Guid VenueId, int? HourlyCapacity, bool IsPremium);
