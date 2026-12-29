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

        var existing = _keypoints.FirstOrDefault(availability => availability.KeypointId == keypointId);
        if (existing is null)
        {
            _keypoints.Add(new KeypointAvailability(keypointId, alwaysOpen, stayMinutes, weeklyHours, exceptions));
        }
        else
        {
            existing.Change(alwaysOpen, stayMinutes, weeklyHours, exceptions);
        }
    }
}
