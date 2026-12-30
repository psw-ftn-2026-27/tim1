using Games.Application.QuestAttempts;
using Games.Domain.QuestAttempts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.QuestAttempts;

internal sealed class QuestAttemptRepository : IQuestAttemptRepository
{
    private readonly GamesDbContext _dbContext;

    public QuestAttemptRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> HasActiveAsync(Guid questId, Guid playerId)
    {
        return _dbContext.QuestAttempts.AnyAsync(attempt => attempt.QuestId == questId
            && attempt.PlayerId == playerId && attempt.Status == QuestAttemptStatus.Active);
    }

    public Task<QuestAttempt?> GetOwnedAsync(Guid attemptId, Guid playerId)
    {
        return _dbContext.QuestAttempts.AsSplitQuery()
            .SingleOrDefaultAsync(attempt => attempt.Id == attemptId && attempt.PlayerId == playerId);
    }

    public Task<bool> HasCompletedAsync(Guid questId, Guid playerId, Guid currentAttemptId)
    {
        return _dbContext.QuestAttempts.AnyAsync(attempt => attempt.QuestId == questId
            && attempt.PlayerId == playerId && attempt.Id != currentAttemptId
            && attempt.Status == QuestAttemptStatus.Completed);
    }

    public async Task<IReadOnlyList<QuestAttempt>> GetForAnalyticsAsync(Guid questId)
    {
        return await _dbContext.QuestAttempts.AsNoTracking()
            .Where(attempt => attempt.QuestId == questId)
            .Include(attempt => attempt.Steps)
            .AsSingleQuery()
            .ToListAsync();
    }

    public async Task<TResult> WithAttemptLockAsync<TResult>(Guid attemptId, Func<Task<TResult>> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // Read all progress after acquiring the attempt row lock.
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM games."QuestAttempts" WHERE "Id" = {attemptId} FOR UPDATE""");

        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }

    public void Add(QuestAttempt attempt)
    {
        _dbContext.QuestAttempts.Add(attempt);
    }
}
