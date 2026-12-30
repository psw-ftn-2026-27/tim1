using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourExecutionStoryTests
{
    private const double EarthRadiusMeters = 6_371_000;
    private const int RadiusMeters = 60;

    private static readonly Coordinate First = new(45.0, 19.0);
    private static readonly Coordinate Second = new(45.1, 19.0);
    private static readonly Coordinate Third = new(45.2, 19.0);
    private static readonly Coordinate FarAway = new(44.0, 20.0);
    // Within the radius of no keypoint, so standing here reaches none of them.
    private static readonly Coordinate Mill = new(45.05, 19.0);

    private static Tour CreateTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Opis ture.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, true, First);
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, true, Second);
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, true, Third);
        return tour;
    }

    private static Tour CreateTourWithLegStories()
    {
        var tour = CreateTour();
        tour.SetLegStory(tour.Keypoints[0].Id, "Priča puta do prve tačke.");
        tour.SetLegStory(tour.Keypoints[1].Id, "Priča puta do druge tačke.");
        tour.SetLegStory(tour.Keypoints[2].Id, "Priča puta do treće tačke.");
        return tour;
    }

    private static void AddStorypoint(Tour tour, int keypointIndex, StorypointKind kind, Coordinate location)
    {
        tour.AddStorypoint(tour.Keypoints[keypointIndex].Id, kind, "Stari mlin", "Priča o mlinu.", location, RadiusMeters);
    }

    private static TourExecution StartExecution(Tour tour)
    {
        return new TourExecutionStarter().Start(WellKnownUsers.Explorer, tour.Id, FarAway, true, [], tour.Keypoints);
    }

    private static Coordinate NorthOf(Coordinate place, double meters)
    {
        return new Coordinate(place.Latitude + meters * 180 / (Math.PI * EarthRadiusMeters), place.Longitude);
    }

    [Fact]
    public void Story_of_the_way_to_the_first_keypoint_is_recorded_as_soon_as_the_tour_starts()
    {
        var tour = CreateTourWithLegStories();

        var execution = StartExecution(tour);

        execution.RecordedLegStories.Select(recorded => recorded.KeypointId).Should().Equal(tour.Keypoints[0].Id);
        execution.CanReadLegStory(tour.Keypoints[0].Id).Should().BeTrue();
    }

    [Fact]
    public void Leg_story_is_recorded_only_once_the_keypoint_before_the_leg_is_reached_even_out_of_order()
    {
        var tour = CreateTourWithLegStories();
        var execution = StartExecution(tour);

        execution.CheckPosition(Second, tour.Keypoints, tour.Storypoints);

        execution.CanReadLegStory(tour.Keypoints[1].Id).Should().BeFalse();
        execution.CanReadLegStory(tour.Keypoints[2].Id).Should().BeTrue();
    }

    [Fact]
    public void Leg_stories_written_during_the_session_are_recorded_in_the_next_check()
    {
        var tour = CreateTour();
        var execution = StartExecution(tour);
        execution.CheckPosition(First, tour.Keypoints, tour.Storypoints);
        tour.SetLegStory(tour.Keypoints[0].Id, "Naknadna priča puta do prve tačke.");
        tour.SetLegStory(tour.Keypoints[1].Id, "Naknadna priča puta do druge tačke.");

        execution.CheckPosition(FarAway, tour.Keypoints, tour.Storypoints);

        execution.RecordedLegStories.Select(recorded => recorded.KeypointId)
            .Should().BeEquivalentTo([tour.Keypoints[0].Id, tour.Keypoints[1].Id]);
    }

    [Theory]
    [InlineData(StorypointKind.OnTheWay, 0, 0, true)]
    [InlineData(StorypointKind.OnTheWay, 1, 0, false)]
    [InlineData(StorypointKind.OnTheWay, 1, 1, true)]
    [InlineData(StorypointKind.AtKeypoint, 0, 0, false)]
    [InlineData(StorypointKind.AtKeypoint, 0, 1, true)]
    [InlineData(StorypointKind.AtKeypoint, 1, 1, false)]
    public void Storypoint_on_the_way_is_visible_once_its_leg_opens_and_one_at_a_keypoint_once_that_keypoint_is_reached(
        StorypointKind kind, int keypointIndex, int reachedKeypoints, bool visible)
    {
        var tour = CreateTour();
        AddStorypoint(tour, keypointIndex, kind, Mill);
        var execution = StartExecution(tour);
        foreach (var keypoint in tour.Keypoints.Take(reachedKeypoints))
        {
            execution.CheckPosition(keypoint.Location, tour.Keypoints, tour.Storypoints);
        }

        var canSee = execution.CanSeeStorypoint(tour.Storypoints[0], tour.Keypoints);

        canSee.Should().Be(visible);
    }

    [Theory]
    [InlineData(RadiusMeters, true)]
    [InlineData(RadiusMeters + 1, false)]
    public void Storypoint_is_discovered_only_within_its_radius(double meters, bool discovered)
    {
        var tour = CreateTour();
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, Mill);
        var execution = StartExecution(tour);

        execution.CheckPosition(NorthOf(Mill, meters), tour.Keypoints, tour.Storypoints);

        execution.HasDiscovered(tour.Storypoints[0].Id).Should().Be(discovered);
    }

    [Fact]
    public void Storypoint_that_is_not_visible_is_not_discovered_even_when_the_tourist_stands_on_it()
    {
        var tour = CreateTour();
        AddStorypoint(tour, 1, StorypointKind.OnTheWay, Mill);
        var execution = StartExecution(tour);

        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        execution.DiscoveredStorypoints.Should().BeEmpty();
    }

    [Fact]
    public void Storypoint_at_a_keypoint_is_discovered_in_the_same_check_that_reaches_the_keypoint()
    {
        var tour = CreateTour();
        AddStorypoint(tour, 0, StorypointKind.AtKeypoint, First);
        var execution = StartExecution(tour);

        execution.CheckPosition(First, tour.Keypoints, tour.Storypoints);

        execution.HasDiscovered(tour.Storypoints[0].Id).Should().BeTrue();
    }

    [Fact]
    public void Storypoints_of_one_check_are_recorded_from_the_nearest_one_after_those_discovered_earlier()
    {
        var tour = CreateTour();
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, NorthOf(Mill, 40));
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, NorthOf(Mill, 20));
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, NorthOf(Mill, 1000));
        var execution = StartExecution(tour);
        execution.CheckPosition(NorthOf(Mill, 1000), tour.Keypoints, tour.Storypoints);

        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        execution.DiscoveredStorypoints.Select(discovered => discovered.StorypointId)
            .Should().Equal(tour.Storypoints[2].Id, tour.Storypoints[1].Id, tour.Storypoints[0].Id);
    }

    [Fact]
    public void Discovered_storypoint_and_recorded_leg_story_are_not_recorded_again()
    {
        var tour = CreateTourWithLegStories();
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, Mill);
        var execution = StartExecution(tour);
        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        execution.DiscoveredStorypoints.Should().ContainSingle();
        execution.RecordedLegStories.Should().ContainSingle();
    }

    [Fact]
    public void Storypoints_the_author_moves_to_an_unreached_keypoint_stay_visible_only_if_discovered()
    {
        var tour = CreateTour();
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, Mill);
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, NorthOf(Mill, 1000));
        var discovered = tour.Storypoints[0];
        var undiscovered = tour.Storypoints[1];
        var execution = StartExecution(tour);
        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        tour.UpdateStorypoint(discovered.Id, tour.Keypoints[2].Id, StorypointKind.AtKeypoint, discovered.Name, discovered.Story, discovered.Location, RadiusMeters);
        tour.UpdateStorypoint(undiscovered.Id, tour.Keypoints[2].Id, StorypointKind.AtKeypoint, undiscovered.Name, undiscovered.Story, undiscovered.Location, RadiusMeters);

        execution.CanSeeStorypoint(discovered, tour.Keypoints).Should().BeTrue();
        execution.CanSeeStorypoint(undiscovered, tour.Keypoints).Should().BeFalse();
    }

    [Fact]
    public void After_the_tour_is_abandoned_only_discovered_storypoints_stay_visible()
    {
        var tour = CreateTour();
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, Mill);
        AddStorypoint(tour, 0, StorypointKind.OnTheWay, NorthOf(Mill, 1000));
        var execution = StartExecution(tour);
        execution.CheckPosition(Mill, tour.Keypoints, tour.Storypoints);

        execution.Abandon();

        execution.CanSeeStorypoint(tour.Storypoints[0], tour.Keypoints).Should().BeTrue();
        execution.CanSeeStorypoint(tour.Storypoints[1], tour.Keypoints).Should().BeFalse();
    }
}
