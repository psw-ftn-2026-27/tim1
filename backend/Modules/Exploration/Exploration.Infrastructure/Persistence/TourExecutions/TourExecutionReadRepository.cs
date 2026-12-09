using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionReadRepository : ITourExecutionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<PurchasedTourDto>> GetPurchasedToursAsync(Guid touristId, List<Guid> tourIds)
    {
        return _dbContext.Tours
            .Where(tour => tourIds.Contains(tour.Id))
            .OrderBy(tour => tour.Name)
            .Select(tour => new PurchasedTourDto(
                tour.Id,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                _dbContext.TourExecutions
                    .Where(execution => execution.TouristId == touristId
                        && execution.TourId == tour.Id
                        && execution.Status == TourExecutionStatus.Active)
                    .Select(execution => (Guid?)execution.Id)
                    .FirstOrDefault()))
            .ToListAsync();
    }
}
