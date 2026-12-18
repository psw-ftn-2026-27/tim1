using Games.Domain.PlayerExplorations;

namespace Games.Application.PlayerExplorations;

public interface IPlayerExplorationRepository
{
    Task<PlayerExploration?> GetByPlayerAsync(Guid playerId);

    /// <summary>The explorations of every player who has discovered at least one of the challenges.</summary>
    Task<IReadOnlyList<PlayerExploration>> GetDiscoveringAnyAsync(IReadOnlyCollection<Guid> challengeIds);

    void Add(PlayerExploration exploration);
}
