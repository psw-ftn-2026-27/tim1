namespace Exploration.Contracts;

/// <summary>
/// The state of a notice ("stanje najave"), as other modules see it.
/// </summary>
public enum VenueNoticeStatus
{
    Pending,
    Confirmed,
    Rejected,
    Cancelled,
    Expired
}
