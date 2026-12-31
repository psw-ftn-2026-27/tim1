using Games.Application.SecretRestaurant;

namespace Games.Application.GuessingRounds;

public interface IGuessingRoundReadRepository
{
    /// <summary>How all players did on one day, each with their own secret place.</summary>
    Task<DayStatisticsDto> GetDayStatisticsAsync(DateOnly date);

    /// <summary>The places the player has discovered, the newest first.</summary>
    Task<IReadOnlyList<DiscoveredPlaceDto>> GetDiscoveredAsync(Guid playerId);
}
