using Games.Application.GastroChallengeTasting;
using Games.Application.TastingLogs;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TastingLogs;

internal sealed class TastingLogReadRepository : ITastingLogReadRepository
{
    private readonly GamesDbContext _dbContext;

    public TastingLogReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The condition must agree with Comparison.IsFinished.
    public async Task<IReadOnlyList<ComparedDishData>> GetPendingComparisonAsync(Guid challengeId, Guid explorerId)
    {
        var pendingComparisons = _dbContext.TastingLogs
            .AsNoTracking()
            .Where(log => log.ChallengeId == challengeId && log.ExplorerId == explorerId)
            .SelectMany(log => log.Comparisons)
            .Where(comparison => comparison.WinnerEntryId == null);
        var entries = _dbContext.GastroChallenges
            .Where(challenge => challenge.Id == challengeId)
            .SelectMany(challenge => challenge.Entries);

        return await (
            from comparison in pendingComparisons
            from entry in entries
            where entry.Id == comparison.FirstEntryId || entry.Id == comparison.SecondEntryId
            orderby entry.Id == comparison.SecondEntryId
            select new ComparedDishData(entry.Id, entry.VenueId, entry.Dish.Name, entry.ImageId))
            .ToListAsync();
    }
}
