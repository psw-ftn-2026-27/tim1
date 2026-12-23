using Exploration.Application.UserPositioning;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly UserPositioningQueries _positioningQueries;
    private readonly UserPositioningService _positioningService;

    public ExplorationApi(UserPositioningQueries positioningQueries, UserPositioningService positioningService)
    {
        _positioningQueries = positioningQueries;
        _positioningService = positioningService;
    }

    public Task SaveCurrentPositionAsync(Guid userId, double? latitude, double? longitude)
        => _positioningService.SaveCurrentPositionAsync(userId, new SaveCurrentPositionDto(latitude, longitude));

    public async Task<UserPositionDto?> GetCurrentPositionAsync(Guid userId)
    {
        var position = await _positioningQueries.GetMyCurrentPositionAsync(userId);
        return position is null ? null : new UserPositionDto(position.Latitude, position.Longitude, position.UpdatedAt);
    }
}
