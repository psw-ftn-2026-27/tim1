using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.KeypointAvailabilityEditing;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.AvailabilitySchedules;

internal sealed class AvailabilityScheduleReadRepository : IAvailabilityScheduleReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public AvailabilityScheduleReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The keypoints live in one JSON column, so the row is read whole and mapped in memory.
    public async Task<Dictionary<Guid, AvailabilityDto>> GetByTourIdAsync(Guid tourId)
    {
        var schedule = await _dbContext.AvailabilitySchedules
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.TourId == tourId);
        if (schedule is null)
        {
            return [];
        }

        return schedule.Keypoints.ToDictionary(
            keypoint => keypoint.KeypointId,
            keypoint => new AvailabilityDto(
                keypoint.AlwaysOpen,
                keypoint.StayMinutes,
                keypoint.WeeklyHours.Select(interval => new OpeningIntervalDto(interval.Day, interval.From, interval.To)).ToList(),
                keypoint.Exceptions.Select(exception => new AvailabilityExceptionDto(exception.Date, exception.From, exception.To)).ToList()));
    }
}
