using Exploration.Domain.TourExecutions;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionRepository
{
    Task<TourExecution?> GetByIdAsync(Guid id);
    Task<Guid?> GetOwnedTourIdAsync(Guid touristId, Guid executionId);
    Task<List<TourExecution>> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<TResult> WithTourExecutionLockAsync<TResult>(Guid touristId, Guid tourId, Func<Task<TResult>> operation);
    void Add(TourExecution execution);
}
