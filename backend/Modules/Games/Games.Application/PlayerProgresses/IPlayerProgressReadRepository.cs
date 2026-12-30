using Games.Application.TourRewards;

namespace Games.Application.PlayerProgresses;

public interface IPlayerProgressReadRepository
{
    Task<TourRewardDto?> GetTourRewardAsync(Guid playerId, Guid tourId);
}
