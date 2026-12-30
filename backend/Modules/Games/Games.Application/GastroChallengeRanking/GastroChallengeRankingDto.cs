using Games.Domain.GastroChallenges;

namespace Games.Application.GastroChallengeRanking;

/// <summary>
/// The ranking of a gastro challenge, current while the challenge is ongoing and final afterwards.
/// MinExplorers is how many explorers an entry needs to win. NoWinnerReason is null when at least
/// one entry is a winner.
/// </summary>
public sealed record GastroChallengeRankingDto(
    string Name,
    string Dish,
    string City,
    DateTime EndsAt,
    bool IsOngoing,
    int MinExplorers,
    IReadOnlyList<RankedEntryDto> Entries,
    NoWinnerReason? NoWinnerReason);

/// <summary>
/// Place and WinPercentage are null for an entry without a finished comparison. WinPercentage is
/// from 0 to 100 and is not rounded.
/// </summary>
public sealed record RankedEntryDto(
    Guid EntryId,
    string DishName,
    Guid ImageId,
    string VenueName,
    int? Place,
    double? WinPercentage,
    int Wins,
    int Losses,
    int ExplorerCount,
    bool IsWinner);
