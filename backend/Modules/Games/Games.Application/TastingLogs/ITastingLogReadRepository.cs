using Games.Application.GastroChallengeTasting;

namespace Games.Application.TastingLogs;

public interface ITastingLogReadRepository
{
    /// <summary>
    /// The two dishes of the comparison that waits for the explorer's choice, the one tasted earlier
    /// first. Empty when no comparison waits.
    /// </summary>
    Task<IReadOnlyList<ComparedDishData>> GetPendingComparisonAsync(Guid challengeId, Guid explorerId);
}
