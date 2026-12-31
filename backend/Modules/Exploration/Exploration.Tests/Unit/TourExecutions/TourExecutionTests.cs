using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourExecutionTests
{
    private const double EarthRadiusMeters = 6_371_000;

    private static readonly Coordinate First = new(45.0, 19.0);
    private static readonly Coordinate Second = new(45.1, 19.0);
    private static readonly Coordinate Third = new(45.2, 19.0);
    private static readonly Coordinate FarAway = new(44.0, 20.0);

    private static IReadOnlyList<Keypoint> CreateKeypoints()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Opis ture.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), "Prva tajna", true, First);
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), "Druga tajna", true, Second);
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), "Treća tajna", true, Third);
        return tour.Keypoints;
    }

    private static TourExecution StartExecution()
    {
        return new TourExecutionStarter().Start(WellKnownUsers.Explorer, Guid.NewGuid(), FarAway, true, [], []);
    }

    private static TourExecution CreateEndedExecution(TourExecutionStatus status, IReadOnlyList<Keypoint> keypoints)
    {
        var execution = StartExecution();
        if (status == TourExecutionStatus.Completed)
        {
            execution.CheckPosition(First, keypoints, []);
            execution.CheckPosition(Second, keypoints, []);
            execution.CheckPosition(Third, keypoints, []);
            execution.Complete(keypoints);
        }
        else
        {
            execution.Abandon();
        }
        return execution;
    }

    private static Coordinate NorthOfFirst(double meters)
    {
        return new Coordinate(First.Latitude + meters * 180 / (Math.PI * EarthRadiusMeters), First.Longitude);
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Keypoint_is_reached_only_within_fifty_meters(double meters, bool reached)
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();

        execution.CheckPosition(NorthOfFirst(meters), keypoints, []);

        execution.ReachedKeypoints.Any(point => point.KeypointId == keypoints[0].Id).Should().Be(reached);
    }

    [Fact]
    public void Already_reached_keypoint_is_not_recorded_again()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(First, keypoints, []);

        execution.CheckPosition(First, keypoints, []);

        execution.ReachedKeypoints.Should().ContainSingle(point => point.KeypointId == keypoints[0].Id);
    }

    [Fact]
    public void Position_check_records_the_share_of_the_tour_that_has_been_walked()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(First, keypoints, []);

        execution.CheckPosition(Second, keypoints, []);

        execution.CompletionPercentage.Should().BeApproximately(100.0 * 2 / 3, 0.001);
    }

    [Fact]
    public void Position_check_records_the_last_activity_even_when_no_keypoint_is_near()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        var startedActivity = execution.LastActivityAt;
        Thread.Sleep(TimeSpan.FromMilliseconds(10));

        execution.CheckPosition(FarAway, keypoints, []);

        execution.LastActivityAt.Should().BeAfter(startedActivity);
        execution.ReachedKeypoints.Should().BeEmpty();
    }

    [Theory]
    [InlineData(TourExecutionStatus.Completed)]
    [InlineData(TourExecutionStatus.Abandoned)]
    public void Ended_session_does_not_accept_a_position_check(TourExecutionStatus status)
    {
        var keypoints = CreateKeypoints();
        var execution = CreateEndedExecution(status, keypoints);

        var checking = () => execution.CheckPosition(First, keypoints, []);

        checking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Active_session_has_no_story_collection()
    {
        var execution = StartExecution();

        var hasCollection = execution.HasStoryCollection();

        hasCollection.Should().BeFalse();
    }

    [Theory]
    [InlineData(TourExecutionStatus.Completed)]
    [InlineData(TourExecutionStatus.Abandoned)]
    public void Ended_session_has_a_story_collection(TourExecutionStatus status)
    {
        var execution = CreateEndedExecution(status, CreateKeypoints());

        var hasCollection = execution.HasStoryCollection();

        hasCollection.Should().BeTrue();
    }

    [Fact]
    public void Keypoint_is_not_reached_before_the_ones_ahead_of_it_in_the_authors_order()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(First, keypoints, []);

        execution.CheckPosition(Third, keypoints, []);

        execution.ReachedKeypoints.Select(point => point.KeypointId).Should().Equal(keypoints[0].Id);
        execution.NextKeypoint(keypoints)!.Id.Should().Be(keypoints[1].Id);
    }

    [Fact]
    public void Keypoint_passed_too_early_is_reached_when_the_tourist_returns_to_it_in_order()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(Second, keypoints, []);
        execution.CheckPosition(First, keypoints, []);

        execution.CheckPosition(Second, keypoints, []);

        execution.ReachedKeypoints.Select(point => point.KeypointId).Should().Equal(keypoints[0].Id, keypoints[1].Id);
    }

    [Fact]
    public void Neighbouring_keypoints_within_reach_are_reached_in_the_same_check()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja trgom", "Opis ture.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Fontana", "Opis fontane.", Guid.NewGuid(), null, true, First);
        tour.AddKeypoint("Spomenik", "Opis spomenika.", Guid.NewGuid(), null, true, NorthOfFirst(40));
        var execution = StartExecution();

        execution.CheckPosition(NorthOfFirst(20), tour.Keypoints, []);

        execution.ReachedKeypoints.Select(point => point.KeypointId).Should().Equal(tour.Keypoints[0].Id, tour.Keypoints[1].Id);
    }

    [Fact]
    public void Tour_cannot_be_completed_before_all_its_keypoints_are_reached()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(First, keypoints, []);
        execution.CheckPosition(Second, keypoints, []);

        var completing = () => execution.Complete(keypoints);

        completing.Should().Throw<DomainException>();
        execution.Status.Should().Be(TourExecutionStatus.Active);
        execution.RequiredKeypointCountAtCompletion.Should().BeNull();
    }

    [Fact]
    public void Completion_counts_the_required_points_even_if_a_previously_reached_point_is_no_longer_required()
    {
        var keypoints = CreateKeypoints();
        var execution = StartExecution();
        execution.CheckPosition(First, keypoints, []);
        execution.CheckPosition(Second, keypoints, []);
        execution.CheckPosition(Third, keypoints, []);

        execution.Complete([keypoints[0], keypoints[1]]);

        execution.RequiredKeypointCountAtCompletion.Should().Be(2);
    }
}
