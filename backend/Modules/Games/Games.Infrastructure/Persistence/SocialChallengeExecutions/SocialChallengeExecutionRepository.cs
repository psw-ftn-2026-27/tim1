using Games.Application.SocialChallengeExecutions;
using Games.Domain.SocialChallengeExecutions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.SocialChallengeExecutions;

internal sealed class SocialChallengeExecutionRepository : ISocialChallengeExecutionRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeExecutionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task WithChallengeLockAsync(Guid challengeId, Func<Task> operation)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // Serialize the entire decision, including joins and presence updates to an existing execution.
        // The challenge row also exists before the first execution, so concurrent first joins queue here.
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT 1 FROM games."SocialChallenges" WHERE "Id" = {challengeId} FOR UPDATE""");

        await operation();
        await transaction.CommitAsync();
    }

    public Task<SocialChallengeExecution?> GetActiveAsync(Guid challengeId)
    {
        return _dbContext.SocialChallengeExecutions.Include(execution => execution.Participants)
            .SingleOrDefaultAsync(execution => execution.ChallengeId == challengeId
                && execution.Status == SocialChallengeExecutionStatus.Active);
    }

    public Task<SocialChallengeExecution?> GetAsync(Guid challengeId, Guid executionId)
    {
        return _dbContext.SocialChallengeExecutions.Include(execution => execution.Participants)
            .SingleOrDefaultAsync(execution => execution.ChallengeId == challengeId && execution.Id == executionId);
    }

    public void Add(SocialChallengeExecution execution)
    {
        _dbContext.SocialChallengeExecutions.Add(execution);
    }
}
