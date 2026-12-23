using Games.Domain.QuestLocationChallenges;

namespace Games.Application.QuestLocationChallenges;

public interface IQuestLocationChallengeRepository
{
    Task<QuestLocationChallenge?> GetAsync(Guid questId, Guid stepId);
    Task<IReadOnlyList<QuestLocationChallenge>> GetForQuestAsync(Guid questId);
    void Add(QuestLocationChallenge challenge);
    void Remove(QuestLocationChallenge challenge);
}
