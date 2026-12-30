namespace Games.Domain.GastroChallenges;

/// <summary>
/// The entries of a gastro challenge from the best to the worst. NoWinnerReason is null when at
/// least one entry is a winner.
/// </summary>
public sealed record GastroRanking(IReadOnlyList<RankedEntry> Entries, NoWinnerReason? NoWinnerReason);

/// <summary>
/// One row of the ranking. ExplorerCount is the number of different explorers who compared the
/// dish. Place and WinPercentage are null for an entry without a finished comparison.
/// </summary>
public sealed record RankedEntry(
    Guid EntryId,
    int? Place,
    double? WinPercentage,
    int Wins,
    int Losses,
    int ExplorerCount,
    bool IsWinner);
