using Games.Application.ExplorationAreas;
using Games.Application.LocationChallenges;
using Games.Domain.ExplorationAreas;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorationAreas;

internal sealed class ExplorationAreaReadRepository : IExplorationAreaReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorationAreaReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ExplorationAreaDto>> GetAllAsync()
    {
        return await ToDtos(_dbContext.ExplorationAreas).ToListAsync();
    }

    public async Task<IReadOnlyList<ExplorationAreaDto>> GetPublishedAsync()
    {
        return await ToDtos(_dbContext.ExplorationAreas.Where(area => area.Status == ExplorationAreaStatus.Published))
            .ToListAsync();
    }

    public Task<ExplorationAreaDto?> GetByIdAsync(Guid id)
    {
        return ToDtos(_dbContext.ExplorationAreas.Where(area => area.Id == id)).SingleOrDefaultAsync();
    }

    public Task<ExplorationAreaDto?> GetVisibleToPlayersAsync(Guid id)
    {
        return ToDtos(_dbContext.ExplorationAreas
                .Where(area => area.Id == id && area.Status != ExplorationAreaStatus.Draft))
            .SingleOrDefaultAsync();
    }

    // Names are not unique, so the ID breaks ties and keeps the order stable.
    private static IQueryable<ExplorationAreaDto> ToDtos(IQueryable<ExplorationArea> areas)
    {
        return areas
            .AsNoTracking()
            .OrderBy(area => area.Name)
            .ThenBy(area => area.Id)
            .Select(area => new ExplorationAreaDto(
                area.Id,
                area.Name,
                area.Description,
                new LocationDto(area.Boundary.Center.Latitude, area.Boundary.Center.Longitude),
                area.Boundary.RadiusMeters,
                area.Status,
                area.ArchivedAt,
                area.ArchivedChallengeIds));
    }
}
