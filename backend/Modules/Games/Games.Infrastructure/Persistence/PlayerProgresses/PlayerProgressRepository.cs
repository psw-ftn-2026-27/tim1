using Games.Application.PlayerProgresses;
using Games.Domain.PlayerProgresses;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PlayerProgresses;

internal sealed class PlayerProgressRepository : IPlayerProgressRepository
{
    private readonly GamesDbContext _dbContext;

    public PlayerProgressRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PlayerProgress?> GetByPlayerAsync(Guid playerId)
        => _dbContext.PlayerProgresses.SingleOrDefaultAsync(progress => progress.PlayerId == playerId);

    public async Task<TResult> WithPlayerProgressLockAsync<TResult>(Guid playerId, Func<Task<TResult>> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // The first claim has no progress row to lock. Scope the transaction lock to the player.
        var lockKey = $"games:tour-rewards:{playerId}";
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))");

        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }

    public void Add(PlayerProgress progress) => _dbContext.PlayerProgresses.Add(progress);
}
