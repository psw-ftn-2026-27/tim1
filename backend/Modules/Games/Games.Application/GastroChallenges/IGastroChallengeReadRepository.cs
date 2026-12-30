using Games.Application.GastroChallengeBrowsing;

namespace Games.Application.GastroChallenges;

public interface IGastroChallengeReadRepository
{
    /// <summary>The challenges that have not ended yet, the one that ends first on top.</summary>
    Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync(DateTime now);

    /// <summary>The entries of the challenge, or null when the challenge does not exist.</summary>
    Task<IReadOnlyList<GastroChallengeEntryData>?> GetEntriesAsync(Guid challengeId);
}
