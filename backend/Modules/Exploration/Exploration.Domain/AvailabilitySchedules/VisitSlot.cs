using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

// The day and time a tourist wants to start, and optionally how they travel. Without a
// transport every tour is planned for walking, or for the first transport it has measured.
public sealed record VisitSlot
{
    public DateOnly Date { get; private init; }
    public TimeOnly Departure { get; private init; }
    public TransportMode? Transport { get; private init; }

    public VisitSlot(DateOnly? date, TimeOnly? departure, TransportMode? transport)
    {
        if (date is null || departure is null)
        {
            throw new DomainException("A visit time requires both a day and a departure time.");
        }

        Date = date.Value;
        Departure = departure.Value;
        Transport = transport;
    }
}
