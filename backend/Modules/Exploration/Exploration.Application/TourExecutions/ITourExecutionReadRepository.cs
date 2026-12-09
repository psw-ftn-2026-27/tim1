using Exploration.Application.TourExecuting;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    Task<List<PurchasedTourDto>> GetPurchasedToursAsync(Guid touristId, List<Guid> tourIds);
}
