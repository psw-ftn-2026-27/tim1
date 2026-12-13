using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourStatistics;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourStatistics;

public class TourStatisticsQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/exploration/tour-statistics";

    // The database keeps times to the microsecond, the seeds to a tenth of one.
    private const double SecondsPrecision = 0.00001;

    public TourStatisticsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_overview_covers_only_their_published_and_archived_tours_and_all_their_sessions()
    {
        var authorsTours = TourSeed.All
            .Where(tour => tour.AuthorId == WellKnownUsers.Explorer && tour.Status != TourStatus.Draft)
            .ToList();
        var sessions = TourExecutionSeed.All
            .Where(execution => authorsTours.Any(tour => tour.Id == execution.TourId))
            .ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var overview = await client.GetFromJsonAsync<TourStatisticsOverviewDto>(Url, JsonOptions);

        overview!.Tours.Select(tour => tour.Id).Should().BeEquivalentTo(authorsTours.Select(tour => tour.Id));
        overview.SessionCount.Should().Be(sessions.Count);
        overview.CompletedPercentage.Should().BeApproximately(
            sessions.Count(execution => execution.Status == TourExecutionStatus.Completed) * 100.0 / sessions.Count,
            0.0001);
    }

    [Fact]
    public async Task Active_sessions_count_only_as_started_and_ended_ones_by_their_outcome()
    {
        var tour = TourSeed.PublishedThreePointTrail;
        var sessions = TourExecutionSeed.All.Where(execution => execution.TourId == tour.Id).ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"{Url}/{tour.Id}", JsonOptions);

        statistics!.StartedCount.Should().Be(sessions.Count);
        statistics.CompletedCount.Should().Be(sessions.Count(execution => execution.Status == TourExecutionStatus.Completed));
        statistics.AbandonedCount.Should().Be(sessions.Count(execution => execution.Status == TourExecutionStatus.Abandoned));
    }

    [Fact]
    public async Task Average_times_use_only_completed_sessions_and_sessions_that_reached_both_keypoints()
    {
        var tour = TourSeed.PublishedThreePointTrail;
        var first = tour.Keypoints[0].Id;
        var second = tour.Keypoints[1].Id;
        var third = tour.Keypoints[2].Id;
        var completed = new[] { TourExecutionSeed.TrailCompleted, TourExecutionSeed.TrailCompletedAgain };
        var reachedFirst = new[]
        {
            TourExecutionSeed.TrailActiveAtFirst,
            TourExecutionSeed.TrailAbandonedAfterFirst,
            TourExecutionSeed.TrailAbandonedAfterSecond,
            TourExecutionSeed.TrailAbandonedAgainAfterSecond,
            TourExecutionSeed.TrailCompleted,
            TourExecutionSeed.TrailCompletedAgain
        };
        var reachedFirstAndSecond = new[]
        {
            TourExecutionSeed.TrailAbandonedAfterSecond,
            TourExecutionSeed.TrailAbandonedAgainAfterSecond,
            TourExecutionSeed.TrailCompleted,
            TourExecutionSeed.TrailCompletedAgain
        };
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"{Url}/{tour.Id}", JsonOptions);

        statistics!.AverageDurationSeconds.Should().BeApproximately(
            completed.Average(execution => (execution.EndedAt!.Value - execution.StartedAt).TotalSeconds),
            SecondsPrecision);
        statistics.Keypoints.Select(keypoint => keypoint.Id).Should().Equal(first, second, third);
        statistics.Keypoints[0].AverageSecondsFromPrevious.Should().BeApproximately(
            reachedFirst.Average(execution => (ReachedAt(execution, first) - execution.StartedAt).TotalSeconds),
            SecondsPrecision);
        statistics.Keypoints[1].AverageSecondsFromPrevious.Should().BeApproximately(
            reachedFirstAndSecond.Average(execution => (ReachedAt(execution, second) - ReachedAt(execution, first)).TotalSeconds),
            SecondsPrecision);
        statistics.Keypoints[2].AverageSecondsFromPrevious.Should().BeApproximately(
            completed.Average(execution => (ReachedAt(execution, third) - ReachedAt(execution, second)).TotalSeconds),
            SecondsPrecision);
    }

    [Fact]
    public async Task Drop_off_keypoint_is_the_one_most_often_reached_last_in_abandoned_sessions()
    {
        var tour = TourSeed.PublishedThreePointTrail;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"{Url}/{tour.Id}", JsonOptions);

        statistics!.DropOffKeypointId.Should().Be(TourExecutionSeed.TrailAbandonedAfterSecond.ReachedKeypoints[^1].KeypointId);
    }

    [Fact]
    public async Task Tour_without_sessions_shows_zeros_and_no_average_times()
    {
        var tour = TourSeed.PublishedMonasteries;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var statistics = await client.GetFromJsonAsync<TourStatisticsDto>($"{Url}/{tour.Id}", JsonOptions);

        statistics!.StartedCount.Should().Be(0);
        statistics.CompletedCount.Should().Be(0);
        statistics.AbandonedCount.Should().Be(0);
        statistics.AverageDurationSeconds.Should().BeNull();
        statistics.DropOffKeypointId.Should().BeNull();
        statistics.Keypoints.Should().HaveCount(tour.Keypoints.Count);
        statistics.Keypoints.Should().OnlyContain(keypoint =>
            keypoint.ReachedCount == 0 && keypoint.ReachedPercentage == 0 && keypoint.AverageSecondsFromPrevious == null);
    }

    [Fact]
    public async Task Statistics_of_another_authors_tour_are_not_shown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"{Url}/{TourSeed.PublishedThreePointTrail.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Statistics_of_an_unpublished_tour_are_not_shown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{TourSeed.DraftWithKeypoints.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized, false)]
    [InlineData(true, HttpStatusCode.Forbidden, false)]
    [InlineData(false, HttpStatusCode.Unauthorized, true)]
    [InlineData(true, HttpStatusCode.Forbidden, true)]
    public async Task Only_a_signed_in_explorer_can_read_tour_statistics(bool signedIn, HttpStatusCode expectedStatus, bool details)
    {
        var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();

        var response = await client.GetAsync(details ? $"{Url}/{TourSeed.PublishedThreePointTrail.Id}" : Url);

        response.StatusCode.Should().Be(expectedStatus);
    }

    private static DateTime ReachedAt(TourExecution execution, Guid keypointId)
    {
        return execution.ReachedKeypoints.Single(reached => reached.KeypointId == keypointId).ReachedAt;
    }
}
