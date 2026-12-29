using Exploration.Application.AvailabilitySchedules;
using Exploration.Domain.AvailabilitySchedules;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.AvailabilitySchedules;

internal sealed class AvailabilityScheduleRepository : IAvailabilityScheduleRepository
{
    private readonly ExplorationDbContext _dbContext;

    public AvailabilityScheduleRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<AvailabilitySchedule?> GetByTourIdAsync(Guid tourId)
    {
        return _dbContext.AvailabilitySchedules.FirstOrDefaultAsync(schedule => schedule.TourId == tourId);
    }

    public void Add(AvailabilitySchedule schedule)
    {
        _dbContext.AvailabilitySchedules.Add(schedule);
    }
}
