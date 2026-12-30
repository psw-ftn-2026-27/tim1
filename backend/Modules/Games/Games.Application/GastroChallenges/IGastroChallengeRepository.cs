using Games.Domain.GastroChallenges;

namespace Games.Application.GastroChallenges;

public interface IGastroChallengeRepository
{
    Task<GastroChallenge?> GetByIdAsync(Guid id);
    void Add(GastroChallenge challenge);
}
