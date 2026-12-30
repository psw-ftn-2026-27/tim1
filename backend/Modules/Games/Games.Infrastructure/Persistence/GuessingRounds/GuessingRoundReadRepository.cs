using Games.Application.GuessingRounds;
using Games.Application.LocationChallenges;
using Games.Application.SecretRestaurant;
using Games.Domain.GuessingRounds;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.GuessingRounds;

internal sealed class GuessingRoundReadRepository : IGuessingRoundReadRepository
{
    private readonly GamesDbContext _dbContext;

    public GuessingRoundReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DayStatisticsDto> GetDayStatisticsAsync(DateOnly date)
    {
        var rounds = _dbContext.GuessingRounds.Where(round => round.Date == date);
        var solved = rounds.Where(round => round.Guesses.Any(guess => guess.IsCorrect));

        return new DayStatisticsDto(
            await rounds.CountAsync(),
            await solved.CountAsync(),
            await solved.AverageAsync(round => (double?)round.Guesses.Count));
    }

    public async Task<IReadOnlyList<DiscoveredPlaceDto>> GetDiscoveredAsync(Guid playerId)
    {
        return await _dbContext.GuessingRounds
            .AsNoTracking()
            .Where(round => round.PlayerId == playerId && round.Guesses.Any(guess => guess.IsCorrect))
            .Join(_dbContext.FoodPlaces, round => round.Secret.FoodPlaceId, place => place.Id,
                (round, place) => new { round, place })
            .OrderByDescending(found => found.round.FinishedAt)
            .Select(found => new DiscoveredPlaceDto(
                found.round.Id,
                found.place.Name,
                new LocationDto(found.place.Location.Latitude, found.place.Location.Longitude),
                found.place.DishName,
                found.place.DishDescription,
                found.round.FinishedAt!.Value,
                found.round.FinishedAt!.Value + GuessingRound.VisitWindow,
                found.round.Arrival == null ? null : found.round.Arrival.ArrivedAt))
            .ToListAsync();
    }
}
