namespace Hospitality.Application.VenueNoticeReviewing;

// The state of a notice ("stanje najave") as the owner sees it. Exploration decides it.
public enum NoticeStatus
{
    Pending,
    Confirmed,
    Rejected,
    Cancelled,
    Expired
}
