using Games.Domain.QuestAttempts;

namespace Games.Application.QuestAttempts;

public interface IQuestAttemptRepository
{
    Task<bool> HasActiveAsync(Guid questId, Guid playerId);
    Task<bool> HasCompletedAsync(Guid questId, Guid playerId, Guid currentAttemptId);
    Task<QuestAttempt?> GetOwnedAsync(Guid attemptId, Guid playerId);
    Task<IReadOnlyList<QuestAttempt>> GetForAnalyticsAsync(Guid questId);
    Task<TResult> WithAttemptLockAsync<TResult>(Guid attemptId, Func<Task<TResult>> operation);
    void Add(QuestAttempt attempt);
}
