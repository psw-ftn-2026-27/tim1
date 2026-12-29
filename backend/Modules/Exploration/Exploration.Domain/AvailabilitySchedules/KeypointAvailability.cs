using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

public sealed class KeypointAvailability : Entity
{
    public const int MaxStayMinutes = 240;

    public Guid KeypointId { get; private set; }
    public bool AlwaysOpen { get; private set; }
    // How long a tourist usually stays at the keypoint, for example a tasting.
    public int StayMinutes { get; private set; }
    public List<OpeningInterval> WeeklyHours { get; private set; }
    public List<AvailabilityException> Exceptions { get; private set; }

    private KeypointAvailability()
    {
        WeeklyHours = null!;
        Exceptions = null!;
    }

    internal KeypointAvailability(Guid keypointId, bool alwaysOpen, int stayMinutes,
        List<OpeningInterval> weeklyHours, List<AvailabilityException> exceptions)
        : base(Guid.NewGuid())
    {
        KeypointId = keypointId;
        WeeklyHours = null!;
        Exceptions = null!;
        Change(alwaysOpen, stayMinutes, weeklyHours, exceptions);
    }

    internal void Change(bool alwaysOpen, int stayMinutes,
        List<OpeningInterval> weeklyHours, List<AvailabilityException> exceptions)
    {
        weeklyHours ??= [];
        exceptions ??= [];
        if (stayMinutes < 0 || stayMinutes > MaxStayMinutes)
        {
            throw new DomainException($"The stay at a keypoint must be between 0 and {MaxStayMinutes} minutes.");
        }
        if (alwaysOpen && (weeklyHours.Count > 0 || exceptions.Count > 0))
        {
            throw new DomainException("A keypoint that is always open has no opening hours or exceptions.");
        }
        if (HasOverlap(weeklyHours))
        {
            throw new DomainException("Opening intervals of the same day cannot overlap.");
        }
        if (exceptions.DistinctBy(exception => exception.Date).Count() != exceptions.Count)
        {
            throw new DomainException("A keypoint can have only one exception per date.");
        }

        AlwaysOpen = alwaysOpen;
        StayMinutes = stayMinutes;
        WeeklyHours = [.. weeklyHours.OrderBy(interval => interval.Day).ThenBy(interval => interval.From)];
        Exceptions = [.. exceptions.OrderBy(exception => exception.Date)];
    }

    private static bool HasOverlap(List<OpeningInterval> intervals)
    {
        for (var first = 0; first < intervals.Count; first++)
        {
            for (var second = first + 1; second < intervals.Count; second++)
            {
                if (intervals[first].Overlaps(intervals[second]))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
