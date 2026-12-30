using Games.Application.GuessingRounds;
using Games.Domain.GuessingRounds;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.GuessingRounds;

internal sealed class GuessingRoundRepository : IGuessingRoundRepository
{
    private readonly GamesDbContext _dbContext;

    public GuessingRoundRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<GuessingRound?> GetForDayAsync(DateOnly date, Guid playerId)
    {
        return _dbContext.GuessingRounds
            .SingleOrDefaultAsync(round => round.PlayerId == playerId && round.Date == date);
    }

    public Task<GuessingRound?> GetOwnedAsync(Guid roundId, Guid playerId)
    {
        return _dbContext.GuessingRounds
            .SingleOrDefaultAsync(round => round.Id == roundId && round.PlayerId == playerId);
    }

    public async Task<IReadOnlyList<GuessingRound>> GetAllOfPlayerAsync(Guid playerId)
    {
        return await _dbContext.GuessingRounds
            .Where(round => round.PlayerId == playerId)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<GuessingRound>> GetForDaysAsync(DateOnly firstDay, DateOnly lastDay)
    {
        return await _dbContext.GuessingRounds
            .Where(round => round.Date >= firstDay && round.Date <= lastDay)
            .ToListAsync();
    }

    public void Add(GuessingRound round)
    {
        _dbContext.GuessingRounds.Add(round);
    }
}
