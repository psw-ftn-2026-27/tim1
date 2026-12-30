using Games.Application.TastingLogs;
using Games.Domain.TastingLogs;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TastingLogs;

internal sealed class TastingLogRepository : ITastingLogRepository
{
    private readonly GamesDbContext _dbContext;

    public TastingLogRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TastingLog?> GetByExplorerAsync(Guid challengeId, Guid explorerId)
    {
        return _dbContext.TastingLogs
            .SingleOrDefaultAsync(log => log.ChallengeId == challengeId && log.ExplorerId == explorerId);
    }

    public async Task<IReadOnlyList<TastingLog>> GetByChallengeAsync(Guid challengeId)
    {
        return await _dbContext.TastingLogs
            .Where(log => log.ChallengeId == challengeId)
            .ToListAsync();
    }

    // The condition must agree with Comparison.IsFinished. A comparison counts for both of its entries.
    public async Task<IReadOnlyDictionary<Guid, int>> CountFinishedComparisonsAsync(Guid challengeId)
    {
        var finishedComparisons = _dbContext.TastingLogs
            .Where(log => log.ChallengeId == challengeId)
            .SelectMany(log => log.Comparisons)
            .Where(comparison => comparison.WinnerEntryId != null);

        return await finishedComparisons.Select(comparison => comparison.FirstEntryId)
            .Concat(finishedComparisons.Select(comparison => comparison.SecondEntryId))
            .GroupBy(entryId => entryId)
            .Select(group => new { EntryId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.EntryId, entry => entry.Count);
    }

    public Task<bool> HasTastingAsync(Guid entryId)
    {
        return _dbContext.TastingLogs.AnyAsync(log => log.Tastings.Any(tasting => tasting.EntryId == entryId));
    }

    public void Add(TastingLog tastingLog)
    {
        _dbContext.TastingLogs.Add(tastingLog);
    }
}
