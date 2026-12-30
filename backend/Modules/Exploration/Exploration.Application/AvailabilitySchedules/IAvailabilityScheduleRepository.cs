using Exploration.Domain.AvailabilitySchedules;

namespace Exploration.Application.AvailabilitySchedules;

public interface IAvailabilityScheduleRepository
{
    Task<AvailabilitySchedule?> GetByTourIdAsync(Guid tourId);
    Task<List<AvailabilitySchedule>> GetByTourIdsAsync(List<Guid> tourIds);
    void Add(AvailabilitySchedule schedule);
}
