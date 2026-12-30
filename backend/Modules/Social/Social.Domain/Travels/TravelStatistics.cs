namespace Social.Domain.Travels;

/// <summary>
/// SolvedChallenges has one item for every challenge type, also when none was solved.
/// ExperienceByMonth goes from the oldest month to the current one.
/// </summary>
public sealed record TravelStatistics(
    int CurrentStreak,
    int LongestStreak,
    int CompletedTourCount,
    int ReachedKeypointCount,
    IReadOnlyList<ChallengeCount> SolvedChallenges,
    IReadOnlyList<MonthlyExperience> ExperienceByMonth);
