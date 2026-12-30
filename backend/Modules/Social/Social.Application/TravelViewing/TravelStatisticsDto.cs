namespace Social.Application.TravelViewing;

/// <summary>
/// SolvedChallenges has one item for every challenge type, also when none was solved.
/// ExperienceByMonth has the last 12 months, from the oldest to the current one.
/// </summary>
public sealed record TravelStatisticsDto(
    int CurrentStreak,
    int LongestStreak,
    int CompletedTourCount,
    int ReachedKeypointCount,
    List<ChallengeCountDto> SolvedChallenges,
    List<MonthlyExperienceDto> ExperienceByMonth);
