using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

/// <summary>
/// Simulates a visit of a tour that starts on a given day and time. The rule spans two
/// aggregates, so it lives here: the tour gives the order of the keypoints and the travel time
/// of each leg, the schedule gives when each keypoint is open and how long the stay is.
/// A tour without a schedule has every keypoint always open.
/// </summary>
public sealed class DeparturePlanner
{
    public const int MaxWaitMinutes = 30;
    public const int DepartureStepMinutes = 15;
    public const int DaysAhead = 7;
    public static readonly TimeOnly FirstDeparture = new(6, 0);
    public static readonly TimeOnly LastDeparture = new(22, 0);

    private static readonly DayOfWeek[] MondayFirstWeek =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public TransportMode ChooseTransport(Tour tour, TransportMode? requested)
    {
        var transport = requested ?? DefaultTransport(tour);
        if (transport is null)
        {
            throw new DomainException("The travel times of the tour are not measured yet.");
        }
        return transport.Value;
    }

    // Walking when the tour has it measured, otherwise the first measured transport; null when none is.
    public TransportMode? DefaultTransport(Tour tour)
    {
        var measured = tour.TransportTimes.Where(time => time.LegSeconds is not null).Select(time => time.Transport).ToList();
        if (measured.Count == 0)
        {
            return null;
        }
        return measured.Contains(TransportMode.Walking) ? TransportMode.Walking : measured[0];
    }

    // Moving between the keypoints plus the stays, without waiting for openings.
    public int EstimateMinutes(Tour tour, AvailabilitySchedule? schedule, TransportMode transport)
    {
        var legSeconds = MeasuredLegs(tour, transport);
        var staySeconds = tour.Keypoints.Sum(keypoint => (schedule?.StayMinutesAt(keypoint.Id) ?? 0) * 60);
        return ToMinutes(legSeconds.Sum() + staySeconds);
    }

    // The total wait when the tour can be done in the slot without a skipped keypoint, otherwise null.
    // A tour without opening hours always fits; a tour with them needs measured legs for the transport.
    public int? WaitInSlot(Tour tour, AvailabilitySchedule? schedule, VisitSlot slot)
    {
        if (!HasOpeningHours(tour, schedule))
        {
            return 0;
        }
        var transport = slot.Transport ?? DefaultTransport(tour);
        if (transport is null || tour.TransportTimes.All(time => time.Transport != transport || time.LegSeconds is null))
        {
            return null;
        }

        var plan = Plan(tour, schedule, transport.Value, slot.Date, slot.Departure);
        return plan.SkippedCount == 0 ? plan.TotalWaitMinutes : null;
    }

    // True when at least one current keypoint is not always open, so the departure time matters.
    public bool HasOpeningHours(Tour tour, AvailabilitySchedule? schedule)
    {
        return schedule is not null && tour.Keypoints.Any(keypoint => !schedule.IsAlwaysOpen(keypoint.Id));
    }

    // The best window of each of the seven days from the first one, listed from Monday to Sunday,
    // with neighbouring days that share a window joined into one run.
    public List<WeekdayRun> FindBestDepartures(Tour tour, AvailabilitySchedule? schedule, TransportMode transport, DateOnly firstDay)
    {
        var runs = new List<WeekdayRun>();
        foreach (var day in MondayFirstWeek)
        {
            var date = firstDay.AddDays(((int)day - (int)firstDay.DayOfWeek + 7) % 7);
            var window = FindWindow(tour, schedule, transport, date);
            if (runs.Count > 0 && runs[^1].Window == window)
            {
                runs[^1] = runs[^1] with { LastDay = day };
            }
            else
            {
                runs.Add(new WeekdayRun(day, day, window));
            }
        }
        return runs;
    }

    private static List<int> MeasuredLegs(Tour tour, TransportMode transport)
    {
        var legSeconds = tour.TransportTimes.FirstOrDefault(time => time.Transport == transport)?.LegSeconds;
        if (legSeconds is null)
        {
            throw new DomainException($"The tour has no measured travel times for {transport}.");
        }
        return legSeconds;
    }

    public DeparturePlan Plan(Tour tour, AvailabilitySchedule? schedule, TransportMode transport, DateOnly date, TimeOnly departure)
    {
        var legSeconds = MeasuredLegs(tour, transport);

        var stops = new List<PlannedStop>();
        var clock = ToSeconds(departure);
        for (var index = 0; index < tour.Keypoints.Count; index++)
        {
            if (index > 0)
            {
                clock += legSeconds[index - 1];
            }
            var keypointId = tour.Keypoints[index].Id;
            var staySeconds = (schedule?.StayMinutesAt(keypointId) ?? 0) * 60;
            var arrival = clock;
            var opensAt = OpensAt(schedule, keypointId, date, arrival, staySeconds);

            var status = opensAt is null ? StopStatus.Skipped : opensAt == arrival ? StopStatus.Open : StopStatus.Waited;
            if (opensAt is not null)
            {
                clock = opensAt.Value + staySeconds;
            }
            stops.Add(new PlannedStop(
                keypointId,
                index + 1,
                ToMinutes(arrival),
                opensAt is null ? 0 : ToMinutes(opensAt.Value - arrival),
                opensAt is null ? 0 : staySeconds / 60,
                status));
        }
        return new DeparturePlan(transport, stops, ToMinutes(clock));
    }

    // The longest run of departures without a skipped keypoint; the earlier one wins a tie.
    public DepartureWindow? FindWindow(Tour tour, AvailabilitySchedule? schedule, TransportMode transport, DateOnly date)
    {
        DepartureWindow? best = null;
        var bestLength = 0;
        TimeOnly? runStart = null;
        var runLength = 0;

        for (var departure = FirstDeparture; departure <= LastDeparture; departure = departure.AddMinutes(DepartureStepMinutes))
        {
            if (Plan(tour, schedule, transport, date, departure).SkippedCount == 0)
            {
                runStart ??= departure;
                runLength++;
                if (runLength > bestLength)
                {
                    best = new DepartureWindow(runStart.Value, departure);
                    bestLength = runLength;
                }
            }
            else
            {
                runStart = null;
                runLength = 0;
            }
        }
        return best;
    }

    // The nearest of the next days on which the same departure skips no keypoint.
    public DateOnly? FindNextFullDay(Tour tour, AvailabilitySchedule? schedule, TransportMode transport, DateOnly date, TimeOnly departure)
    {
        for (var day = 1; day <= DaysAhead; day++)
        {
            var candidate = date.AddDays(day);
            if (Plan(tour, schedule, transport, candidate, departure).SkippedCount == 0)
            {
                return candidate;
            }
        }
        return null;
    }

    // When the visit of the keypoint can start: on arrival if it is open for the whole stay,
    // at the opening if that comes soon enough, or null when the keypoint is skipped.
    private static int? OpensAt(AvailabilitySchedule? schedule, Guid keypointId, DateOnly date, int arrival, int staySeconds)
    {
        if (schedule is null || schedule.IsAlwaysOpen(keypointId))
        {
            return arrival;
        }

        int? opensAt = null;
        foreach (var interval in schedule.OpeningOn(keypointId, date))
        {
            var from = ToSeconds(interval.From);
            var to = ToSeconds(interval.To);
            var start = Math.Max(arrival, from);
            if (start - arrival <= MaxWaitMinutes * 60 && start + staySeconds <= to && (opensAt is null || start < opensAt))
            {
                opensAt = start;
            }
        }
        return opensAt;
    }

    private static int ToSeconds(TimeOnly time) => (int)time.ToTimeSpan().TotalSeconds;

    private static int ToMinutes(int seconds) => (int)Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero);
}
