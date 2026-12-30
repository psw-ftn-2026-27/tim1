using Games.Application.PlayerExplorations;
using Games.Domain.PlayerExplorations;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PlayerExplorations;

internal sealed class PlayerExplorationRepository : IPlayerExplorationRepository
{
    private readonly GamesDbContext _dbContext;

    public PlayerExplorationRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PlayerExploration?> GetByPlayerAsync(Guid playerId)
    {
        return _dbContext.PlayerExplorations.SingleOrDefaultAsync(exploration => exploration.PlayerId == playerId);
    }

    public async Task<IReadOnlyList<PlayerExploration>> GetDiscoveringAnyAsync(IReadOnlyCollection<Guid> challengeIds)
    {
        var ids = challengeIds.ToList();
        return await _dbContext.PlayerExplorations
            .Where(exploration => exploration.Discoveries.Any(discovery => ids.Contains(discovery.ChallengeId)))
            .ToListAsync();
    }

    public void Add(PlayerExploration exploration)
    {
        _dbContext.PlayerExplorations.Add(exploration);
    }
}
