using Games.Domain.PlayerProgresses;

namespace Games.Application.PlayerProgresses;

public interface IPlayerProgressRepository
{
    Task<PlayerProgress?> GetByPlayerAsync(Guid playerId);
    Task<TResult> WithPlayerProgressLockAsync<TResult>(Guid playerId, Func<Task<TResult>> operation);
    void Add(PlayerProgress progress);
}
