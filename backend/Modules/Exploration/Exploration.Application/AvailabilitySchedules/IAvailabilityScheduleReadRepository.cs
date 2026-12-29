using Exploration.Application.KeypointAvailabilityEditing;

namespace Exploration.Application.AvailabilitySchedules;

public interface IAvailabilityScheduleReadRepository
{
    // The saved availability of the tour's keypoints, by keypoint ID; empty when nothing is saved.
    Task<Dictionary<Guid, AvailabilityDto>> GetByTourIdAsync(Guid tourId);
}
