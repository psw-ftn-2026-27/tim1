using Games.Domain.GastroChallenges;

namespace Games.Application.GastroChallenges;

public interface IGastroChallengeRepository
{
    Task<GastroChallenge?> GetByIdAsync(Guid id);

    /// <summary>Every challenge the venue has entered, including those that have ended.</summary>
    Task<IReadOnlyList<GastroChallenge>> GetEnteredByAsync(Guid venueId);

    /// <summary>Every other challenge the venue has entered, including those that have ended.</summary>
    Task<IReadOnlyList<GastroChallenge>> GetOthersEnteredByAsync(Guid venueId, Guid challengeId);

    void Add(GastroChallenge challenge);
}
