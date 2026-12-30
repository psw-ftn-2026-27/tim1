using Games.Domain.ChallengeCompletions;

namespace Games.Application.ChallengeCompletions;

public interface IChallengeCompletionRepository
{
    Task<ChallengeCompletion?> GetByPlayerAndChallengeAsync(Guid playerId, Guid challengeId);
    Task<IReadOnlyList<ChallengeCompletion>> GetByPlayerAsync(Guid playerId);
    Task<IReadOnlyList<ChallengeCompletion>> GetByChallengesAsync(IReadOnlyCollection<Guid> challengeIds);
    void Add(ChallengeCompletion completion);
}
