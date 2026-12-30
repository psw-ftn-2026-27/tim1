using Games.Domain.TastingLogs;

namespace Games.Domain.GastroChallenges;

/// <summary>
/// Ranks the entries of a gastro challenge by the finished comparisons of all explorers. Entries
/// compared by at least 5 different explorers are ahead of the others, and entries without a
/// comparison are last. Within a group the higher percentage of wins is ahead, then the higher
/// number of explorers; entries equal in both share a place and the next place is skipped.
/// The entries are in the challenge and the comparisons in the tasting logs, so it receives both.
/// </summary>
public sealed class GastroRankingCalculator
{
    public const int MinExplorers = 5;

    public GastroRanking Rank(GastroChallenge challenge, IReadOnlyCollection<TastingLog> tastingLogs, DateTime now)
    {
        var isOngoing = challenge.IsOngoingAt(now);

        // The ID keeps the order of entries that share a place stable.
        var scores = challenge.Entries
            .Select(entry => CalculateScore(entry.Id, tastingLogs))
            .OrderByDescending(score => score.ExplorerCount >= MinExplorers)
            .ThenByDescending(score => score.WinPercentage.HasValue)
            .ThenByDescending(score => score.WinPercentage)
            .ThenByDescending(score => score.ExplorerCount)
            .ThenBy(score => score.EntryId)
            .ToList();

        var entries = scores.Select(score => ToRankedEntry(score, FindPlace(score, scores), isOngoing)).ToList();

        return new GastroRanking(entries, FindNoWinnerReason(entries, isOngoing));
    }

    /// <summary>The results of one entry against every entry it was compared with.</summary>
    public IReadOnlyList<DuelResult> GetDuels(Guid entryId, IReadOnlyCollection<TastingLog> tastingLogs)
    {
        return tastingLogs
            .SelectMany(log => FinishedComparisonsOf(entryId, log))
            .GroupBy(comparison => comparison.FirstEntryId == entryId ? comparison.SecondEntryId : comparison.FirstEntryId)
            .Select(duels => new DuelResult(
                duels.Key,
                duels.Count(comparison => comparison.WinnerEntryId == entryId),
                duels.Count(comparison => comparison.WinnerEntryId != entryId)))
            .ToList();
    }

    private static EntryScore CalculateScore(Guid entryId, IReadOnlyCollection<TastingLog> tastingLogs)
    {
        var comparisons = tastingLogs.SelectMany(log => FinishedComparisonsOf(entryId, log)).ToList();
        var wins = comparisons.Count(comparison => comparison.WinnerEntryId == entryId);
        var explorerCount = tastingLogs
            .Where(log => FinishedComparisonsOf(entryId, log).Any())
            .Select(log => log.ExplorerId)
            .Distinct()
            .Count();

        return new EntryScore(
            entryId,
            comparisons.Count == 0 ? null : 100.0 * wins / comparisons.Count,
            wins,
            comparisons.Count - wins,
            explorerCount);
    }

    private static IEnumerable<Comparison> FinishedComparisonsOf(Guid entryId, TastingLog log)
    {
        return log.Comparisons
            .Where(comparison => comparison.IsFinished)
            .Where(comparison => comparison.FirstEntryId == entryId || comparison.SecondEntryId == entryId);
    }

    // Entries that share a place all get the position of the first of them. An equal number of
    // explorers also means the same group.
    private static int? FindPlace(EntryScore score, List<EntryScore> orderedScores)
    {
        if (score.WinPercentage is null)
        {
            return null;
        }

        return 1 + orderedScores.FindIndex(other =>
            other.WinPercentage == score.WinPercentage && other.ExplorerCount == score.ExplorerCount);
    }

    private static RankedEntry ToRankedEntry(EntryScore score, int? place, bool isOngoing)
    {
        var isWinner = !isOngoing && place == 1 && score.ExplorerCount >= MinExplorers;

        return new RankedEntry(
            score.EntryId, place, score.WinPercentage, score.Wins, score.Losses, score.ExplorerCount, isWinner);
    }

    private static NoWinnerReason? FindNoWinnerReason(List<RankedEntry> entries, bool isOngoing)
    {
        if (isOngoing)
        {
            return NoWinnerReason.Ongoing;
        }

        return entries.Any(entry => entry.IsWinner) ? null : NoWinnerReason.NotEnoughExplorers;
    }

    private sealed record EntryScore(Guid EntryId, double? WinPercentage, int Wins, int Losses, int ExplorerCount);
}
