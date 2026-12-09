using Games.Domain.Quests;

namespace Games.Application.Quests;

public interface IQuestRepository
{
    Task<Quest?> GetByIdAsync(Guid questId);
    Task<Quest?> GetOwnedAsync(Guid questId, Guid authorId);
    Task<TResult> WithQuestLockAsync<TResult>(Guid questId, Func<Task<TResult>> operation);
    void Add(Quest quest);
}
