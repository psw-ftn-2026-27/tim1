using Exploration.Application.TourExecuting;
using Exploration.Application.TourStatistics;
using Exploration.Contracts;
using Shared.Domain;

namespace Exploration.Application.TourExecutions;

public interface ITourExecutionReadRepository
{
    Task<CompletedTourSessionDto?> GetCompletedTourSessionAsync(Guid userId, Guid sessionId);
    Task<List<PurchasedTourDto>> GetPurchasedToursAsync(Guid touristId, List<Guid> tourIds);
    Task<List<TouristExecutionDto>> GetByTouristAsync(Guid touristId);
    Task<PageResult<CompletedTourExecutionDto>> GetCompletedSessionsAsync(Guid touristId, int page, int pageSize);
    Task<TourStatisticsOverviewDto> GetAuthorOverviewAsync(Guid authorId);
    // Null when the tour does not exist, belongs to another author, or is a draft.
    Task<TourStatisticsDto?> GetTourStatisticsAsync(Guid authorId, Guid tourId);
}
