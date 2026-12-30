using Games.Application.GastroChallengeBrowsing;
using Games.Application.GastroChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.GastroChallenges;

internal sealed class GastroChallengeReadRepository : IGastroChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public GastroChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The condition must agree with GastroChallenge.IsOngoingAt. A challenge starts when it is
    // published, so every stored one has started. The ID breaks ties and keeps the order stable.
    public async Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync(DateTime now)
    {
        return await _dbContext.GastroChallenges
            .AsNoTracking()
            .Where(challenge => challenge.Period.EndsAt > now)
            .OrderBy(challenge => challenge.Period.EndsAt)
            .ThenBy(challenge => challenge.Id)
            .Select(challenge => new OngoingGastroChallengeDto(
                challenge.Id,
                challenge.Name,
                challenge.Dish,
                challenge.City,
                challenge.Period.EndsAt))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<GastroChallengeEntryData>?> GetEntriesAsync(Guid challengeId)
    {
        return await _dbContext.GastroChallenges
            .AsNoTracking()
            .Where(challenge => challenge.Id == challengeId)
            .Select(challenge => challenge.Entries
                .Select(entry => new GastroChallengeEntryData(
                    entry.Id,
                    entry.VenueId,
                    entry.Dish.Name,
                    entry.Dish.Description,
                    entry.Dish.Price,
                    entry.ImageId))
                .ToList())
            .SingleOrDefaultAsync();
    }
}
