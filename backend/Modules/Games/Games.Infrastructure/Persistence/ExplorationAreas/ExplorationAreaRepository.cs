using Games.Application.ExplorationAreas;
using Games.Domain.ExplorationAreas;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorationAreas;

internal sealed class ExplorationAreaRepository : IExplorationAreaRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorationAreaRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ExplorationArea?> GetByIdAsync(Guid id)
    {
        return _dbContext.ExplorationAreas.SingleOrDefaultAsync(area => area.Id == id);
    }

    public async Task<IReadOnlyList<ExplorationArea>> GetPublishedAsync()
    {
        return await _dbContext.ExplorationAreas
            .Where(area => area.Status == ExplorationAreaStatus.Published)
            .ToListAsync();
    }

    public void Add(ExplorationArea area)
    {
        _dbContext.ExplorationAreas.Add(area);
    }

    public void Remove(ExplorationArea area)
    {
        _dbContext.ExplorationAreas.Remove(area);
    }
}
