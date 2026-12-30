using Games.Domain.TastingLogs;

namespace Games.Application.TastingLogs;

public interface ITastingLogRepository
{
    Task<TastingLog?> GetByExplorerAsync(Guid challengeId, Guid explorerId);

    /// <summary>The tasting logs of all explorers in the challenge.</summary>
    Task<IReadOnlyList<TastingLog>> GetByChallengeAsync(Guid challengeId);

    /// <summary>
    /// In how many finished comparisons of all explorers each entry of the challenge took part. An
    /// entry that took part in none is left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> CountFinishedComparisonsAsync(Guid challengeId);

    /// <summary>Whether any explorer has tasted the dish of the entry.</summary>
    Task<bool> HasTastingAsync(Guid entryId);

    void Add(TastingLog tastingLog);
}
