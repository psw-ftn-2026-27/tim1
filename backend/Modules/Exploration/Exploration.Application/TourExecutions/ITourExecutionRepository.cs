using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    Task<TourExecution?> GetByIdAsync(Guid id);
    Task<List<TourExecution>> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    void Add(TourExecution execution);
}
