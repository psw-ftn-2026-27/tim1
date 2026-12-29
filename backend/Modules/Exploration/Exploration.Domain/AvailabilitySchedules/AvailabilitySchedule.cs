using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.AvailabilitySchedules;

/// <summary>
/// When the keypoints of one tour are open and how long a tourist stays at each. The tour is
/// known by ID only; the methods that check it receive it. A keypoint without an entry here is
/// always open, with no stay.
/// </summary>
public sealed class AvailabilitySchedule : AggregateRoot
{
    private readonly List<KeypointAvailability> _keypoints = [];

    public Guid TourId { get; private set; }
    public IReadOnlyList<KeypointAvailability> Keypoints => _keypoints;

    private AvailabilitySchedule() { }

    public AvailabilitySchedule(Guid tourId) : base(Guid.NewGuid())
    {
        TourId = tourId;
    }

    // A new entry replaces everything the keypoint had before.
    public void SetKeypointAvailability(Tour tour, Guid keypointId, bool alwaysOpen, int stayMinutes,
        List<OpeningInterval> weeklyHours, List<AvailabilityException> exceptions)
    {
        if (tour.Id != TourId)
        {
            throw new DomainException("The schedule belongs to another tour.");
        }
        if (tour.Status == TourStatus.Archived)
        {
            throw new DomainException("The opening hours of an archived tour cannot be changed.");
        }
        if (tour.Keypoints.All(keypoint => keypoint.Id != keypointId))
        {
            throw new NotFoundException($"Keypoint {keypointId} does not exist.");
        }

        var existing = Find(keypointId);
        if (existing is null)
        {
            _keypoints.Add(new KeypointAvailability(keypointId, alwaysOpen, stayMinutes, weeklyHours, exceptions));
        }
        else
        {
            existing.Change(alwaysOpen, stayMinutes, weeklyHours, exceptions);
        }
    }

    // A keypoint without an entry is always open, with no stay.
    public bool IsAlwaysOpen(Guid keypointId)
    {
        return Find(keypointId)?.AlwaysOpen ?? true;
    }

    public int StayMinutesAt(Guid keypointId)
    {
        return Find(keypointId)?.StayMinutes ?? 0;
    }

    // When the keypoint is open on the date: the exception for the date if there is one,
    // otherwise the weekly hours of its weekday. Empty when it is closed all day.
    public List<OpeningInterval> OpeningOn(Guid keypointId, DateOnly date)
    {
        var availability = Find(keypointId);
        if (availability is null || availability.AlwaysOpen)
        {
            return [new OpeningInterval(date.DayOfWeek, TimeOnly.MinValue, TimeOnly.MaxValue)];
        }

        var exception = availability.Exceptions.FirstOrDefault(candidate => candidate.Date == date);
        if (exception is not null)
        {
            return exception.Closed ? [] : [new OpeningInterval(date.DayOfWeek, exception.From!.Value, exception.To!.Value)];
        }
        return availability.WeeklyHours.Where(interval => interval.Day == date.DayOfWeek).ToList();
    }

    private KeypointAvailability? Find(Guid keypointId)
    {
        return _keypoints.FirstOrDefault(availability => availability.KeypointId == keypointId);
    }
}
