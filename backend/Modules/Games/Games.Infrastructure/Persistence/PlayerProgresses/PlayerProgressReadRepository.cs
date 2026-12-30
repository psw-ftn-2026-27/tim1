using Games.Application.PlayerProgresses;
using Games.Application.TourRewards;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PlayerProgresses;

internal sealed class PlayerProgressReadRepository : IPlayerProgressReadRepository
{
    private readonly GamesDbContext _dbContext;

    public PlayerProgressReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourRewardDto?> GetTourRewardAsync(Guid playerId, Guid tourId)
    {
        return _dbContext.PlayerProgresses
            .Where(progress => progress.PlayerId == playerId)
            .SelectMany(progress => progress.TourRewards)
            .Where(reward => reward.TourId == tourId)
            .Select(reward => new TourRewardDto(reward.TourId, reward.FirstCompletedSessionId, reward.ExperiencePointsAwarded))
            .SingleOrDefaultAsync();
    }
}
