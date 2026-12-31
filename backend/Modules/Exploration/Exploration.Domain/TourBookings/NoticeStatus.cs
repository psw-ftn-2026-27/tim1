namespace Exploration.Domain.TourBookings;

// The state of a notice ("stanje najave"). Expired is never stored: it is derived from the time,
// see VenueNotice.StatusAt.
public enum NoticeStatus
{
    Pending,
    Confirmed,
    Rejected,
    Cancelled,
    Expired
}
