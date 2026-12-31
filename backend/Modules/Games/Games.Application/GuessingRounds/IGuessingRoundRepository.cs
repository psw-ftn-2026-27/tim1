using Games.Domain.GuessingRounds;

namespace Games.Application.GuessingRounds;

public interface IGuessingRoundRepository
{
    Task<GuessingRound?> GetForDayAsync(DateOnly date, Guid playerId);
    Task<GuessingRound?> GetOwnedAsync(Guid roundId, Guid playerId);

    /// <summary>Every round the player has started so far.</summary>
    Task<IReadOnlyList<GuessingRound>> GetAllOfPlayerAsync(Guid playerId);

    /// <summary>The rounds of every player between two dates, both included.</summary>
    Task<IReadOnlyList<GuessingRound>> GetForDaysAsync(DateOnly firstDay, DateOnly lastDay);

    void Add(GuessingRound round);
}
