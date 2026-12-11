using Games.Domain.ExplorationAreas;

namespace Games.Application.ExplorationAreas;

public interface IExplorationAreaRepository
{
    Task<ExplorationArea?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<ExplorationArea>> GetPublishedAsync();
    void Add(ExplorationArea area);
    void Remove(ExplorationArea area);
}
