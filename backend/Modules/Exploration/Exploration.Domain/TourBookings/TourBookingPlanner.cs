using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourBookings;

/// <summary>
/// The booking planner ("planer zakazivanja"). The rules need the tour, its schedule, the facts
/// other modules hold about the venues and the other bookings of the day, so they live here and
/// not in one booking. The tourist chooses a local day and time in Serbia; this is also the one
/// place they become a moment in UTC.
/// </summary>
public sealed class TourBookingPlanner
{
    private static readonly TimeZoneInfo SerbianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    private readonly DeparturePlanner _departurePlanner;

    public TourBookingPlanner(DeparturePlanner departurePlanner)
    {
        _departurePlanner = departurePlanner;
    }

    /// <summary>The moment in UTC of a local day and time in Serbia.</summary>
    public DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        return ToUtc(date.ToDateTime(time));
    }

    /// <summary>The date in Serbia at the given moment in UTC.</summary>
    public DateOnly DateOf(DateTime utcNow)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, SerbianTime));
    }

    /// <summary>The time of day in Serbia at the given moment in UTC.</summary>
    public TimeOnly TimeOf(DateTime utc)
    {
        return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, SerbianTime));
    }

    // The entries of the group into the premium venues of the tour, each with whether it has room.
    public List<VenueEntry> PlanVenueEntries(
        Tour tour,
        AvailabilitySchedule? schedule,
        TransportMode transport,
        DateOnly date,
        TimeOnly departure,
        int people,
        IReadOnlyList<VenueFacts> venues,
        IReadOnlyList<TourBooking> bookings,
        DateTime now)
    {
        var plan = _departurePlanner.Plan(tour, schedule, transport, date, departure);
        return VenueEntries(tour, plan, date, people, venues, bookings, now);
    }

    // P10: the nearest later departure of the same day in steps of 15 minutes, otherwise the first
    // one of the next day, that skips no keypoint and has room in every venue; or none.
    public SuggestedDeparture? FindSuggestion(
        Tour tour,
        AvailabilitySchedule? schedule,
        TransportMode transport,
        DateOnly date,
        TimeOnly departure,
        int people,
        IReadOnlyList<VenueFacts> venues,
        IReadOnlyList<TourBooking> bookings,
        DateTime now)
    {
        var step = DeparturePlanner.DepartureStepMinutes;
        for (var candidate = departure.AddMinutes(step); candidate > departure && candidate <= DeparturePlanner.LastDeparture; candidate = candidate.AddMinutes(step))
        {
            if (Fits(tour, schedule, transport, date, candidate, people, venues, bookings, now))
            {
                return new SuggestedDeparture(date, candidate);
            }
        }

        var nextDay = date.AddDays(1);
        for (var candidate = DeparturePlanner.FirstDeparture; candidate <= DeparturePlanner.LastDeparture; candidate = candidate.AddMinutes(step))
        {
            if (Fits(tour, schedule, transport, nextDay, candidate, people, venues, bookings, now))
            {
                return new SuggestedDeparture(nextDay, candidate);
            }
        }
        return null;
    }

    public TourBooking Book(
        Guid touristId,
        Tour tour,
        AvailabilitySchedule? schedule,
        TransportMode transport,
        DateOnly date,
        TimeOnly departure,
        int people,
        IReadOnlyList<VenueFacts> venues,
        IReadOnlyList<TourBooking> bookings,
        DateTime now,
        bool purchased)
    {
        if (!purchased)
        {
            throw new DomainException("Only a purchased tour can be booked.");
        }
        if (!tour.GroupSize.Contains(people))
        {
            throw new DomainException($"The group must have from {tour.GroupSize.Min} to {tour.GroupSize.Max} people.");
        }
        if (departure < DeparturePlanner.FirstDeparture || departure > DeparturePlanner.LastDeparture)
        {
            throw new DomainException($"A departure must be between {DeparturePlanner.FirstDeparture} and {DeparturePlanner.LastDeparture}.");
        }
        if (ToUtc(date, departure) <= now)
        {
            throw new DomainException("A departure in the past cannot be booked.");
        }
        if (date > DateOf(now).AddDays(DeparturePlanner.DaysAhead))
        {
            throw new DomainException($"A departure can be booked at most {DeparturePlanner.DaysAhead} days ahead.");
        }

        var plan = _departurePlanner.Plan(tour, schedule, transport, date, departure);
        if (plan.SkippedCount > 0)
        {
            throw new DomainException("At this departure the tour skips a keypoint.");
        }
        var entries = VenueEntries(tour, plan, date, people, venues, bookings, now);
        if (entries.Any(entry => !entry.HasRoom))
        {
            throw new DomainException("A venue on the tour has no room for the group at that time.");
        }

        return new TourBooking(tour.Id, touristId, ToUtc(date, departure), transport, people, entries);
    }

    // A suggestion is a departure that could be booked: not in the past and not too far ahead.
    private bool Fits(
        Tour tour,
        AvailabilitySchedule? schedule,
        TransportMode transport,
        DateOnly date,
        TimeOnly departure,
        int people,
        IReadOnlyList<VenueFacts> venues,
        IReadOnlyList<TourBooking> bookings,
        DateTime now)
    {
        if (ToUtc(date, departure) <= now || date > DateOf(now).AddDays(DeparturePlanner.DaysAhead))
        {
            return false;
        }
        var plan = _departurePlanner.Plan(tour, schedule, transport, date, departure);
        return plan.SkippedCount == 0
            && VenueEntries(tour, plan, date, people, venues, bookings, now).All(entry => entry.HasRoom);
    }

    // P2: the group enters on arrival plus the wait and counts in that hour. P3: the venue has room
    // when the people already coming in that hour plus the group fit its capacity; no capacity
    // means no room. P4: only a venue whose owner is premium gets a notice.
    private List<VenueEntry> VenueEntries(
        Tour tour,
        DeparturePlan plan,
        DateOnly date,
        int people,
        IReadOnlyList<VenueFacts> venues,
        IReadOnlyList<TourBooking> bookings,
        DateTime now)
    {
        var entries = new List<VenueEntry>();
        foreach (var stop in plan.Stops.Where(stop => stop.Status != StopStatus.Skipped))
        {
            var venueId = tour.Keypoints.First(keypoint => keypoint.Id == stop.KeypointId).VenueId;
            var venue = venueId is null ? null : venues.FirstOrDefault(candidate => candidate.VenueId == venueId);
            if (venue is null || !venue.IsPremium)
            {
                continue;
            }

            var entryMinute = stop.ArrivalMinute + stop.WaitMinutes;
            var entryAt = ToUtc(date.ToDateTime(TimeOnly.MinValue).AddMinutes(entryMinute));
            var occupied = bookings.Sum(booking => booking.PeopleEnteringInHourOf(venue.VenueId, entryAt, now));
            var hasRoom = venue.HourlyCapacity is not null && occupied + people <= venue.HourlyCapacity;
            entries.Add(new VenueEntry(stop.KeypointId, venue.VenueId, entryAt, entryMinute, hasRoom));
        }
        return entries;
    }

    private static DateTime ToUtc(DateTime local)
    {
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), SerbianTime);
    }
}
