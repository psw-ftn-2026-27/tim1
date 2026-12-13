using Exploration.Application.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourStatistics;

public sealed class TourStatisticsQueries
{
    private readonly ITourExecutionReadRepository _executionReadRepository;

    public TourStatisticsQueries(ITourExecutionReadRepository executionReadRepository)
    {
        _executionReadRepository = executionReadRepository;
    }

    public Task<TourStatisticsOverviewDto> GetMyOverviewAsync(Guid authorId)
    {
        return _executionReadRepository.GetAuthorOverviewAsync(authorId);
    }

    public async Task<TourStatisticsDto> GetTourStatisticsAsync(Guid authorId, Guid tourId)
    {
        var statistics = await _executionReadRepository.GetTourStatisticsAsync(authorId, tourId);
        if (statistics is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return statistics;
    }
}
