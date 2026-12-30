using Games.Application.GastroChallengeBrowsing;
using Games.Application.GastroChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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

    // The condition must stay the opposite of the one in GetOngoingAsync, so every challenge is in one of the lists.
    public async Task<PageResult<FinishedGastroChallengeDto>> GetFinishedAsync(DateTime now, int page, int pageSize)
    {
        var finished = _dbContext.GastroChallenges
            .AsNoTracking()
            .Where(challenge => challenge.Period.EndsAt <= now);

        var totalCount = await finished.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        if (offset >= totalCount)
        {
            return new PageResult<FinishedGastroChallengeDto>([], totalCount);
        }

        var items = await finished
            .OrderByDescending(challenge => challenge.Period.EndsAt)
            .ThenBy(challenge => challenge.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .Select(challenge => new FinishedGastroChallengeDto(
                challenge.Id,
                challenge.Name,
                challenge.Dish,
                challenge.City,
                challenge.Period.EndsAt))
            .ToListAsync();

        return new PageResult<FinishedGastroChallengeDto>(items, totalCount);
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
