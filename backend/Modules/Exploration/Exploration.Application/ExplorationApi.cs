using Exploration.Application.TourExecutions;
using Exploration.Application.UserPositioning;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly UserPositioningQueries _positioningQueries;
    private readonly UserPositioningService _positioningService;
    private readonly ITourExecutionReadRepository _executionReadRepository;

    public ExplorationApi(
        UserPositioningQueries positioningQueries,
        UserPositioningService positioningService,
        ITourExecutionReadRepository executionReadRepository)
    {
        _positioningQueries = positioningQueries;
        _positioningService = positioningService;
        _executionReadRepository = executionReadRepository;
    }

    public Task SaveCurrentPositionAsync(Guid userId, double? latitude, double? longitude)
        => _positioningService.SaveCurrentPositionAsync(userId, new SaveCurrentPositionDto(latitude, longitude));

    public async Task<UserPositionDto?> GetCurrentPositionAsync(Guid userId)
    {
        var position = await _positioningQueries.GetMyCurrentPositionAsync(userId);
        return position is null ? null : new UserPositionDto(position.Latitude, position.Longitude, position.UpdatedAt);
    }

    public async Task<List<TourVisitDto>> GetTravelHistoryAsync(Guid userId)
    {
        var executions = await _executionReadRepository.GetByTouristAsync(userId);

        return executions
            .Select(execution => new TourVisitDto(
                execution.TourId,
                execution.CompletedAt,
                execution.ReachedKeypoints
                    .Select(reached => new KeypointVisitDto(reached.KeypointId, reached.ReachedAt))
                    .ToList()))
            .ToList();
    }
}
