using Games.Application.ChallengeCompletions;
using Games.Domain.ChallengeCompletions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ChallengeCompletions;

internal sealed class ChallengeCompletionRepository : IChallengeCompletionRepository
{
    private readonly GamesDbContext _dbContext;

    public ChallengeCompletionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ChallengeCompletion?> GetByPlayerAndChallengeAsync(Guid playerId, Guid challengeId)
    {
        return _dbContext.ChallengeCompletions
            .SingleOrDefaultAsync(completion => completion.PlayerId == playerId && completion.ChallengeId == challengeId);
    }

    public async Task<IReadOnlyList<ChallengeCompletion>> GetByPlayerAsync(Guid playerId)
    {
        return await _dbContext.ChallengeCompletions
            .Where(completion => completion.PlayerId == playerId)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ChallengeCompletion>> GetByChallengesAsync(IReadOnlyCollection<Guid> challengeIds)
    {
        var ids = challengeIds.ToList();
        return await _dbContext.ChallengeCompletions
            .Where(completion => ids.Contains(completion.ChallengeId))
            .ToListAsync();
    }

    public void Add(ChallengeCompletion completion)
    {
        _dbContext.ChallengeCompletions.Add(completion);
    }
}
