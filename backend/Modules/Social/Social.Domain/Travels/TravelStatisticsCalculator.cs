namespace Social.Domain.Travels;

/// <summary>
/// Calculates the statistics of one user from all their tour visits and solved challenges.
/// All given times are in UTC; days and months are counted by the time in Serbia (P8).
/// </summary>
public static class TravelStatisticsCalculator
{
    private const int MonthsShown = 12;

    private static readonly TimeZoneInfo SerbianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public static TravelStatistics Calculate(
        IReadOnlyList<TourVisit> visits, IReadOnlyList<SolvedChallenge> challenges, DateTime now)
    {
        var today = ToSerbianDay(now);
        var activeDays = FindActiveDays(visits, challenges);

        return new TravelStatistics(
            CalculateCurrentStreak(activeDays, today),
            CalculateLongestStreak(activeDays),
            CountCompletedTours(visits),
            CountReachedKeypoints(visits),
            CountChallengesByType(challenges),
            SumExperienceByMonth(challenges, today));
    }

    // P4
    private static HashSet<DateOnly> FindActiveDays(
        IReadOnlyList<TourVisit> visits, IReadOnlyList<SolvedChallenge> challenges)
    {
        var reachedAt = visits.SelectMany(visit => visit.ReachedKeypoints).Select(keypoint => keypoint.ReachedAt);
        var completedAt = visits.Select(visit => visit.CompletedAt).OfType<DateTime>();
        var solvedAt = challenges.Select(challenge => challenge.SolvedAt);

        return reachedAt.Concat(completedAt).Concat(solvedAt).Select(ToSerbianDay).ToHashSet();
    }

    // P6: a user who has not been active yet today still keeps yesterday's streak.
    private static int CalculateCurrentStreak(HashSet<DateOnly> activeDays, DateOnly today)
    {
        var lastDay = activeDays.Contains(today) ? today : today.AddDays(-1);
        return CountActiveDaysEndingOn(lastDay, activeDays);
    }

    // P5
    private static int CalculateLongestStreak(HashSet<DateOnly> activeDays)
    {
        return activeDays
            .Where(day => !activeDays.Contains(day.AddDays(1)))
            .Select(lastDay => CountActiveDaysEndingOn(lastDay, activeDays))
            .DefaultIfEmpty(0)
            .Max();
    }

    private static int CountActiveDaysEndingOn(DateOnly lastDay, HashSet<DateOnly> activeDays)
    {
        var count = 0;
        while (activeDays.Contains(lastDay.AddDays(-count)))
        {
            count++;
        }
        return count;
    }

    // P2
    private static int CountCompletedTours(IReadOnlyList<TourVisit> visits)
    {
        return visits.Where(visit => visit.CompletedAt is not null).Select(visit => visit.TourId).Distinct().Count();
    }

    // P3
    private static int CountReachedKeypoints(IReadOnlyList<TourVisit> visits)
    {
        return visits
            .SelectMany(visit => visit.ReachedKeypoints)
            .Select(keypoint => keypoint.KeypointId)
            .Distinct()
            .Count();
    }

    private static List<ChallengeCount> CountChallengesByType(IReadOnlyList<SolvedChallenge> challenges)
    {
        return Enum.GetValues<ChallengeType>()
            .Select(type => new ChallengeCount(type, challenges.Count(challenge => challenge.Type == type)))
            .ToList();
    }

    // P7
    private static List<MonthlyExperience> SumExperienceByMonth(
        IReadOnlyList<SolvedChallenge> challenges, DateOnly today)
    {
        var firstMonth = ToMonth(today).AddMonths(1 - MonthsShown);

        return Enumerable.Range(0, MonthsShown)
            .Select(offset => firstMonth.AddMonths(offset))
            .Select(month => new MonthlyExperience(
                month,
                challenges
                    .Where(challenge => ToMonth(ToSerbianDay(challenge.SolvedAt)) == month)
                    .Sum(challenge => challenge.ExperiencePoints)))
            .ToList();
    }

    private static DateOnly ToMonth(DateOnly day)
    {
        return new DateOnly(day.Year, day.Month, 1);
    }

    private static DateOnly ToSerbianDay(DateTime utc)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, SerbianTime));
    }
}
