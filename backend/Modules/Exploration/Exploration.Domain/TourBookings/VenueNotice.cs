using Shared.Domain;

namespace Exploration.Domain.TourBookings;

/// <summary>
/// A notice ("najava u lokalu") that a group will enter a venue at a keypoint of a booked tour.
/// The keypoint and the venue are known by ID only. EntryAt is in UTC; the group counts in the
/// hour it enters, however long it stays.
/// </summary>
public sealed class VenueNotice : Entity
{
    public const int ExpiryMinutes = 30;

    public Guid KeypointId { get; private set; }
    public Guid VenueId { get; private set; }
    public DateTime EntryAt { get; private set; }
    // Only Pending, Confirmed, Rejected and Cancelled are ever stored.
    public NoticeStatus Status { get; private set; }

    private VenueNotice() { }

    internal VenueNotice(Guid keypointId, Guid venueId, DateTime entryAt) : base(Guid.NewGuid())
    {
        KeypointId = keypointId;
        VenueId = venueId;
        EntryAt = entryAt;
        Status = NoticeStatus.Pending;
    }

    // "Stanje najave u datom trenutku": a notice still waiting or confirmed expires when the session
    // has not started by half an hour after the departure. The departure belongs to the booking.
    internal NoticeStatus StatusAt(DateTime now, bool sessionStarted, DateTime departure)
    {
        var isOpen = Status is NoticeStatus.Pending or NoticeStatus.Confirmed;
        if (isOpen && !sessionStarted && now >= departure.AddMinutes(ExpiryMinutes))
        {
            return NoticeStatus.Expired;
        }
        return Status;
    }

    // "Da li najava zauzima mesta u datom trenutku".
    internal bool OccupiesAt(DateTime now, bool sessionStarted, DateTime departure)
    {
        return StatusAt(now, sessionStarted, departure) is NoticeStatus.Pending or NoticeStatus.Confirmed;
    }

    internal bool IsOpen()
    {
        return Status is NoticeStatus.Pending or NoticeStatus.Confirmed;
    }

    internal void Confirm()
    {
        Status = NoticeStatus.Confirmed;
    }

    internal void Reject()
    {
        Status = NoticeStatus.Rejected;
    }

    internal void Cancel()
    {
        Status = NoticeStatus.Cancelled;
    }
}
