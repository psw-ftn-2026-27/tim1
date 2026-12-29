using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeypointAvailabilityEditing;

public sealed class KeypointAvailabilityEditingQueries
{
    // A keypoint without saved opening hours is always open, with no stay.
    private static readonly AvailabilityDto AlwaysOpen = new(true, 0, [], []);

    private readonly ITourReadRepository _tourReadRepository;
    private readonly IAvailabilityScheduleReadRepository _scheduleReadRepository;

    public KeypointAvailabilityEditingQueries(
        ITourReadRepository tourReadRepository,
        IAvailabilityScheduleReadRepository scheduleReadRepository)
    {
        _tourReadRepository = tourReadRepository;
        _scheduleReadRepository = scheduleReadRepository;
    }

    // Every keypoint of the tour, in the tour's order, with its saved or default availability.
    public async Task<List<KeypointAvailabilityDto>> GetTourAvailabilityAsync(Guid tourId, Guid authorId)
    {
        var keypoints = await _tourReadRepository.GetKeypointsAsync(tourId, authorId);
        if (keypoints is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        var saved = await _scheduleReadRepository.GetByTourIdAsync(tourId);

        return keypoints
            .Select(keypoint => new KeypointAvailabilityDto(
                keypoint.Id, keypoint.Name, saved.GetValueOrDefault(keypoint.Id, AlwaysOpen)))
            .ToList();
    }
}
