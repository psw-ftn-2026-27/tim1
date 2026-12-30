using FluentAssertions;
using Social.Domain.Travels;
using Xunit;

namespace Social.Tests.Unit.Travels;

public class TravelStatisticsCalculatorTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    private static SolvedChallenge CreateChallenge(DateTime solvedAt, int experiencePoints = 10) =>
        new(ChallengeType.Quiz, solvedAt, experiencePoints);

    private static TourVisit CreateVisit(Guid tourId, DateTime? completedAt, params ReachedKeypoint[] reachedKeypoints) =>
        new(tourId, completedAt, reachedKeypoints);

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]
    public void Current_streak_lasts_until_a_whole_day_passes_without_activity(int daysSinceLastActivity, int expectedStreak)
    {
        var lastActivity = Now.AddDays(-daysSinceLastActivity);
        SolvedChallenge[] challenges = [CreateChallenge(lastActivity), CreateChallenge(lastActivity.AddDays(-1))];

        var statistics = TravelStatisticsCalculator.Calculate([], challenges, Now);

        statistics.CurrentStreak.Should().Be(expectedStreak);
    }

    [Fact]
    public void Longest_streak_joins_consecutive_days_with_any_activity_and_ends_with_a_day_without_one()
    {
        var firstDay = Now.AddDays(-20);
        TourVisit[] visits =
        [
            CreateVisit(Guid.NewGuid(), firstDay.AddDays(1), new ReachedKeypoint(Guid.NewGuid(), firstDay))
        ];
        SolvedChallenge[] challenges =
        [
            CreateChallenge(firstDay.AddDays(2)),
            CreateChallenge(firstDay.AddDays(4)),
            CreateChallenge(firstDay.AddDays(5))
        ];

        var statistics = TravelStatisticsCalculator.Calculate(visits, challenges, Now);

        statistics.LongestStreak.Should().Be(3);
    }

    [Fact]
    public void Repeated_tour_and_repeated_keypoint_count_once()
    {
        var tourId = Guid.NewGuid();
        var keypointId = Guid.NewGuid();
        TourVisit[] visits =
        [
            CreateVisit(tourId, Now.AddDays(-5), new ReachedKeypoint(keypointId, Now.AddDays(-5))),
            CreateVisit(tourId, Now, new ReachedKeypoint(keypointId, Now))
        ];

        var statistics = TravelStatisticsCalculator.Calculate(visits, [], Now);

        statistics.CompletedTourCount.Should().Be(1);
        statistics.ReachedKeypointCount.Should().Be(1);
    }

    [Fact]
    public void Keypoints_of_an_abandoned_tour_count_but_the_tour_does_not()
    {
        TourVisit[] visits =
        [
            CreateVisit(
                Guid.NewGuid(),
                null,
                new ReachedKeypoint(Guid.NewGuid(), Now),
                new ReachedKeypoint(Guid.NewGuid(), Now))
        ];

        var statistics = TravelStatisticsCalculator.Calculate(visits, [], Now);

        statistics.CompletedTourCount.Should().Be(0);
        statistics.ReachedKeypointCount.Should().Be(2);
    }

    [Fact]
    public void Experience_is_split_over_the_last_twelve_months()
    {
        SolvedChallenge[] challenges =
        [
            CreateChallenge(new DateTime(2025, 6, 20, 12, 0, 0, DateTimeKind.Utc), 100),
            CreateChallenge(new DateTime(2025, 7, 10, 12, 0, 0, DateTimeKind.Utc), 30),
            CreateChallenge(new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc), 20),
            CreateChallenge(new DateTime(2026, 6, 14, 12, 0, 0, DateTimeKind.Utc), 50)
        ];

        var statistics = TravelStatisticsCalculator.Calculate([], challenges, Now);

        statistics.ExperienceByMonth.Should().Equal(
            new MonthlyExperience(new DateOnly(2025, 7, 1), 30),
            new MonthlyExperience(new DateOnly(2025, 8, 1), 0),
            new MonthlyExperience(new DateOnly(2025, 9, 1), 0),
            new MonthlyExperience(new DateOnly(2025, 10, 1), 0),
            new MonthlyExperience(new DateOnly(2025, 11, 1), 0),
            new MonthlyExperience(new DateOnly(2025, 12, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 1, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 2, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 3, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 4, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 5, 1), 0),
            new MonthlyExperience(new DateOnly(2026, 6, 1), 70));
    }

    [Fact]
    public void Activity_after_midnight_in_Serbia_belongs_to_the_new_day_and_month()
    {
        var beforeMidnightInSerbia = new DateTime(2026, 5, 31, 21, 30, 0, DateTimeKind.Utc);
        var afterMidnightInSerbia = new DateTime(2026, 5, 31, 22, 30, 0, DateTimeKind.Utc);
        SolvedChallenge[] challenges =
        [
            CreateChallenge(beforeMidnightInSerbia, 10),
            CreateChallenge(afterMidnightInSerbia, 25)
        ];

        var statistics = TravelStatisticsCalculator.Calculate([], challenges, Now);

        statistics.LongestStreak.Should().Be(2);
        statistics.ExperienceByMonth[^1].ExperiencePoints.Should().Be(25);
    }
}
