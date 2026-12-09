using Games.Application.QuestLocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.QuestLocationChallenges;

internal sealed class QuestLocationChallengeRepository : IQuestLocationChallengeRepository
{
    private readonly GamesDbContext _dbContext;

    public QuestLocationChallengeRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<QuestLocationChallenge?> GetAsync(Guid questId, Guid stepId)
    {
        return _dbContext.QuestLocationChallenges
            .SingleOrDefaultAsync(challenge => challenge.Id == stepId && challenge.QuestId == questId);
    }

    public async Task<IReadOnlyList<QuestLocationChallenge>> GetForQuestAsync(Guid questId)
    {
        return await _dbContext.QuestLocationChallenges.Where(challenge => challenge.QuestId == questId).ToListAsync();
    }

    public void Add(QuestLocationChallenge challenge) => _dbContext.QuestLocationChallenges.Add(challenge);

    public void Remove(QuestLocationChallenge challenge) => _dbContext.QuestLocationChallenges.Remove(challenge);
}
