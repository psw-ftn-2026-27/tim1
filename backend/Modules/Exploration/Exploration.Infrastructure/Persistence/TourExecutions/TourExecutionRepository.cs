using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionRepository : ITourExecutionRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourExecution?> GetByIdAsync(Guid id)
    {
        return _dbContext.TourExecutions.FirstOrDefaultAsync(execution => execution.Id == id);
    }

    public Task<List<TourExecution>> GetByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId && execution.TourId == tourId)
            .ToListAsync();
    }

    public Task<Guid?> GetOwnedTourIdAsync(Guid touristId, Guid executionId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.Id == executionId && execution.TouristId == touristId)
            .Select(execution => (Guid?)execution.TourId)
            .SingleOrDefaultAsync();
    }

    public async Task<TResult> WithTourExecutionLockAsync<TResult>(Guid touristId, Guid tourId, Func<Task<TResult>> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // The first start has no session row to lock. Later changes use the same per-tourist lock.
        var key = $"exploration:tour-executions:{touristId}:{tourId}";
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))");

        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }

    public void Add(TourExecution execution)
    {
        _dbContext.TourExecutions.Add(execution);
    }
}
