using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourBookings;

/// <summary>
/// A tourist's booking ("zakazivanje") of one departure of one tour for a group, with a notice for
/// every premium venue on the way. The tour and the tourist are known by ID only. Departure is in
/// UTC. A booking is made only through <see cref="TourBookingPlanner"/>, which checks the rules
/// that need the other bookings.
/// </summary>
public sealed class TourBooking : AggregateRoot
{
    private readonly List<VenueNotice> _notices = [];

    public Guid TourId { get; private set; }
    public Guid TouristId { get; private set; }
    public DateTime Departure { get; private set; }
    public TransportMode Transport { get; private set; }
    public int People { get; private set; }
    // Once the session of the tour starts, the notices no longer expire (P7).
    public bool SessionStarted { get; private set; }
    public bool SuggestionDeclined { get; private set; }
    public IReadOnlyList<VenueNotice> Notices => _notices;

    private TourBooking() { }

    internal TourBooking(Guid tourId, Guid touristId, DateTime departure, TransportMode transport, int people, IEnumerable<VenueEntry> entries)
        : base(Guid.NewGuid())
    {
        TourId = tourId;
        TouristId = touristId;
        Departure = departure;
        Transport = transport;
        People = people;
        _notices.AddRange(entries.Select(entry => new VenueNotice(entry.KeypointId, entry.VenueId, entry.EntryAt)));
    }

    // P12: only before the departure; the notices that are still open are cancelled.
    public void Cancel(DateTime now)
    {
        if (now >= Departure)
        {
            throw new DomainException("A booking can be cancelled only before its departure.");
        }

        CancelOpenNotices(_notices);
    }

    // "Lokal potvrđuje najavu" (P1, P2).
    public void ConfirmNotice(Guid noticeId, Guid venueId, DateTime now)
    {
        var notice = FindDecidableNotice(noticeId, venueId, now);

        notice.Confirm();
    }

    // "Lokal odbija najavu" (P1, P2); every other notice of the booking is cancelled (P9).
    public void RejectNotice(Guid noticeId, Guid venueId, DateTime now)
    {
        var notice = FindDecidableNotice(noticeId, venueId, now);

        notice.Reject();
        CancelOpenNotices(_notices);
    }

    // "Vlasnik još može da odluči": the notice is pending and the departure has not come yet. Before
    // the departure a notice cannot have expired, so the stored status is enough.
    public bool CanBeDecided(VenueNotice notice, DateTime now)
    {
        return notice.Status == NoticeStatus.Pending && now < Departure;
    }

    public void StartSession()
    {
        SessionStarted = true;
    }

    // P8: the notices of the venues the tourist has not reached are cancelled.
    public void AbandonTour(IReadOnlyCollection<Guid> reachedKeypointIds)
    {
        CancelOpenNotices(_notices.Where(notice => !reachedKeypointIds.Contains(notice.KeypointId)));
    }

    public void DeclineSuggestion()
    {
        if (!IsRejectedByVenue())
        {
            throw new DomainException("Only a booking rejected by a venue has a suggestion to decline.");
        }

        SuggestionDeclined = true;
    }

    // "Da li zakazivanje nudi predlog drugog termina": only a booking a venue rejected, while the
    // tourist has not declined the suggestion and the rejected departure has not come yet.
    public bool OffersSuggestion(DateTime now)
    {
        return IsRejectedByVenue() && !SuggestionDeclined && now < Departure;
    }

    public NoticeStatus NoticeStatusAt(VenueNotice notice, DateTime now)
    {
        return notice.StatusAt(now, SessionStarted, Departure);
    }

    public bool NoticeOccupiesAt(VenueNotice notice, DateTime now)
    {
        return notice.OccupiesAt(now, SessionStarted, Departure);
    }

    // The people this booking brings into the venue in the hour of the given entry (P2, P3).
    internal int PeopleEnteringInHourOf(Guid venueId, DateTime entryAt, DateTime now)
    {
        var occupies = _notices.Any(notice => notice.VenueId == venueId
            && IsSameHour(notice.EntryAt, entryAt)
            && notice.OccupiesAt(now, SessionStarted, Departure));
        return occupies ? People : 0;
    }

    // A notice of another venue is not found, so a venue cannot tell it exists (P1).
    private VenueNotice FindDecidableNotice(Guid noticeId, Guid venueId, DateTime now)
    {
        var notice = _notices.FirstOrDefault(candidate => candidate.Id == noticeId && candidate.VenueId == venueId)
            ?? throw new NotFoundException($"Venue {venueId} has no notice {noticeId} in this booking.");
        if (!CanBeDecided(notice, now))
        {
            throw new DomainException("Only a pending notice can be decided, and only before the departure.");
        }
        return notice;
    }

    private bool IsRejectedByVenue()
    {
        return _notices.Any(notice => notice.Status == NoticeStatus.Rejected);
    }

    private static void CancelOpenNotices(IEnumerable<VenueNotice> notices)
    {
        foreach (var notice in notices.Where(notice => notice.IsOpen()))
        {
            notice.Cancel();
        }
    }

    // Serbian time differs from UTC by whole hours, so an hour in UTC is the same hour locally.
    private static bool IsSameHour(DateTime first, DateTime second)
    {
        return first.Date == second.Date && first.Hour == second.Hour;
    }
}
