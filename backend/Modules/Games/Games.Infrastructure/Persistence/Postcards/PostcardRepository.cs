using Games.Application.Postcards;
using Games.Domain.Postcards;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Postcards;

internal sealed class PostcardRepository : IPostcardRepository
{
    private readonly GamesDbContext _dbContext;

    public PostcardRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Postcard?> GetOwnedAsync(Guid ownerId, Guid sessionId)
        => _dbContext.Postcards.SingleOrDefaultAsync(postcard => postcard.OwnerId == ownerId && postcard.SessionId == sessionId);

    public async Task<TResult> WithSessionLockAsync<TResult>(Guid sessionId, Func<Task<TResult>> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // The first save has no postcard row to lock.
        var lockKey = $"games:postcards:{sessionId}";
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))");

        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }

    public void Add(Postcard postcard) => _dbContext.Postcards.Add(postcard);
}
