using Games.Application.GastroChallengeBrowsing;
using Shared.Domain;

namespace Games.Application.GastroChallenges;

public interface IGastroChallengeReadRepository
{
    /// <summary>The challenges that have not ended yet, the one that ends first on top.</summary>
    Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync(DateTime now);

    /// <summary>One page of the challenges that have ended, the one that ended last on top.</summary>
    Task<PageResult<FinishedGastroChallengeDto>> GetFinishedAsync(DateTime now, int page, int pageSize);

    /// <summary>The entries of the challenge, or null when the challenge does not exist.</summary>
    Task<IReadOnlyList<GastroChallengeEntryData>?> GetEntriesAsync(Guid challengeId);
}
