using Games.Domain.SocialChallengeExecutions;

namespace Games.Application.SocialChallengeExecutions;

public interface ISocialChallengeExecutionRepository
{
    Task WithChallengeLockAsync(Guid challengeId, Func<Task> operation);
    Task<SocialChallengeExecution?> GetActiveAsync(Guid challengeId);
    Task<SocialChallengeExecution?> GetAsync(Guid challengeId, Guid executionId);
    void Add(SocialChallengeExecution execution);
}
