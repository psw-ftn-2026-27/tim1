using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

// One stretch of a weekday when a keypoint is open. It stays within the day, so a bar open
// past midnight is entered as two intervals on two days.
public sealed record OpeningInterval
{
    public DayOfWeek Day { get; private init; }
    public TimeOnly From { get; private init; }
    public TimeOnly To { get; private init; }

    private OpeningInterval() { }

    public OpeningInterval(DayOfWeek day, TimeOnly from, TimeOnly to)
    {
        if (from >= to)
        {
            throw new DomainException("An opening interval must start before it ends.");
        }

        Day = day;
        From = from;
        To = to;
    }

    public bool Overlaps(OpeningInterval other)
    {
        return Day == other.Day && From < other.To && other.From < To;
    }
}
