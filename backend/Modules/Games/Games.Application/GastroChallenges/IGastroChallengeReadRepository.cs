using Games.Application.GastroChallengeBrowsing;

namespace Games.Application.GastroChallenges;

public interface IGastroChallengeReadRepository
{
    /// <summary>The challenges that have not ended yet, the one that ends first on top.</summary>
    Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync(DateTime now);
}
