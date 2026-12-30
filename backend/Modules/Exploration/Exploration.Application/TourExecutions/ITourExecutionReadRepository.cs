using Exploration.Application.TourExecuting;
using Exploration.Application.TourStatistics;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    Task<List<PurchasedTourDto>> GetPurchasedToursAsync(Guid touristId, List<Guid> tourIds);
    Task<List<TouristExecutionDto>> GetByTouristAsync(Guid touristId);
    Task<TourStatisticsOverviewDto> GetAuthorOverviewAsync(Guid authorId);
    // Null when the tour does not exist, belongs to another author, or is a draft.
    Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid authorId, Guid tourId);
}
