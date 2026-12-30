using Games.Application.ChallengeCompletions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ChallengeCompletions;

internal sealed class ChallengeCompletionReadRepository : IChallengeCompletionReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ChallengeCompletionReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> GetTotalExperiencePointsAsync(Guid playerId)
    {
        return _dbContext.ChallengeCompletions
            .Where(completion => completion.PlayerId == playerId)
            .SumAsync(completion => completion.ExperiencePointsAwarded);
    }
}
