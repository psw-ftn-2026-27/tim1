using Games.Application.Quests;
using Games.Domain.Quests;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Quests;

internal sealed class QuestRepository : IQuestRepository
{
    private readonly GamesDbContext _dbContext;

    public QuestRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Quest?> GetByIdAsync(Guid questId)
    {
        return _dbContext.Quests.Include(quest => quest.Steps).SingleOrDefaultAsync(quest => quest.Id == questId);
    }

    public Task<Quest?> GetOwnedAsync(Guid questId, Guid authorId)
    {
        return _dbContext.Quests.Include(quest => quest.Steps)
            .SingleOrDefaultAsync(quest => quest.Id == questId && quest.AuthorId == authorId);
    }

    public async Task<TResult> WithQuestLockAsync<TResult>(Guid questId, Func<Task<TResult>> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // Every change reads the quest only after acquiring its row lock.
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM games."Quests" WHERE "Id" = {questId} FOR UPDATE""");

        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }

    public void Add(Quest quest)
    {
        _dbContext.Quests.Add(quest);
    }
}
