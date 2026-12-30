using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

// Replaces the weekly hours on one date: either the keypoint is closed (no times) or it is open
// in a single interval.
public sealed record AvailabilityException
{
    public DateOnly Date { get; private init; }
    public TimeOnly? From { get; private init; }
    public TimeOnly? To { get; private init; }

    public bool Closed => From is null;

    private AvailabilityException() { }

    public AvailabilityException(DateOnly date, TimeOnly? from, TimeOnly? to)
    {
        if (from.HasValue != to.HasValue)
        {
            throw new DomainException("An exception is either closed or has both a start and an end.");
        }
        if (from >= to)
        {
            throw new DomainException("The interval of an exception must start before it ends.");
        }

        Date = date;
        From = from;
        To = to;
    }
}
