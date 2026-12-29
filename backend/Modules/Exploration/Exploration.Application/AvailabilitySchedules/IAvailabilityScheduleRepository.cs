using Exploration.Domain.AvailabilitySchedules;

namespace Exploration.Application.AvailabilitySchedules;

public interface IAvailabilityScheduleRepository
{
    Task<AvailabilitySchedule?> GetByTourIdAsync(Guid tourId);
    void Add(AvailabilitySchedule schedule);
}
