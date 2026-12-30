using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourLegStoryTests
{
    private static readonly string LongDescription = new('o', 100);

    // Every leg has a story: "Priča 1" leads to the first keypoint, "Priča 2" to the second, and so on.
    private static Tour CreatePublishedTourWithFourLegStories()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", LongDescription, TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, false, new Coordinate(45.0, 19.0));
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, false, new Coordinate(45.1, 19.1));
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, false, new Coordinate(45.2, 19.2));
        tour.AddKeypoint("Četvrta tačka", "Opis četvrte tačke.", Guid.NewGuid(), null, false, new Coordinate(45.3, 19.3));
        tour.SetLegStory(tour.Keypoints[0].Id, "Priča 1");
        tour.SetLegStory(tour.Keypoints[1].Id, "Priča 2");
        tour.SetLegStory(tour.Keypoints[2].Id, "Priča 3");
        tour.SetLegStory(tour.Keypoints[3].Id, "Priča 4");
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600, 600])]);
        tour.Publish(0);
        return tour;
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Leg_story_cannot_be_replaced_with_an_empty_text(string emptyStory)
    {
        var tour = CreatePublishedTourWithFourLegStories();

        var change = () => tour.SetLegStory(tour.Keypoints[1].Id, emptyStory);

        change.Should().Throw<DomainException>();
        tour.Keypoints[1].LegStory.Should().Be("Priča 2");
    }

    [Fact]
    public void Leg_story_cannot_be_removed_from_a_published_tour_that_has_buyers()
    {
        var tour = CreatePublishedTourWithFourLegStories();

        var removal = () => tour.RemoveLegStory(tour.Keypoints[1].Id, true);

        removal.Should().Throw<DomainException>();
        tour.Keypoints[1].LegStory.Should().Be("Priča 2");
    }

    [Fact]
    public void Leg_stories_of_an_archived_tour_cannot_be_written_or_removed()
    {
        var tour = CreatePublishedTourWithFourLegStories();
        tour.Archive();

        var change = () => tour.SetLegStory(tour.Keypoints[1].Id, "Nova priča");
        var removal = () => tour.RemoveLegStory(tour.Keypoints[1].Id, false);

        change.Should().Throw<DomainException>();
        removal.Should().Throw<DomainException>();
        tour.Keypoints[1].LegStory.Should().Be("Priča 2");
    }

    [Fact]
    public void Removing_a_keypoint_deletes_the_stories_of_the_legs_to_it_and_from_it_and_keeps_the_others()
    {
        var tour = CreatePublishedTourWithFourLegStories();

        tour.RemoveKeypoint(tour.Keypoints[1].Id, false);

        tour.Keypoints.Select(keypoint => keypoint.LegStory).Should().Equal("Priča 1", null, "Priča 4");
    }

    [Fact]
    public void Moving_a_keypoint_keeps_every_leg_story_and_its_storypoints()
    {
        var tour = CreatePublishedTourWithFourLegStories();
        var moved = tour.Keypoints[1];
        var atKeypoint = new Coordinate(45.11, 19.11);
        var onTheWay = new Coordinate(45.05, 19.05);
        tour.AddStorypoint(moved.Id, StorypointKind.AtKeypoint, "Stara lipa", "Priča o lipi.", atKeypoint, 50);
        tour.AddStorypoint(moved.Id, StorypointKind.OnTheWay, "Kovačnica", "Priča o kovačnici.", onTheWay, 80);

        tour.UpdateKeypoint(moved.Id, moved.Name, moved.Description, moved.ImageId, null, new Coordinate(45.5, 19.5), false);

        tour.Keypoints.Select(keypoint => keypoint.LegStory).Should().Equal("Priča 1", "Priča 2", "Priča 3", "Priča 4");
        tour.Storypoints.Should().HaveCount(2);
        tour.Storypoints[0].Should().BeEquivalentTo(new { KeypointId = moved.Id, Kind = StorypointKind.AtKeypoint, Name = "Stara lipa", Story = "Priča o lipi.", Location = atKeypoint, RadiusMeters = 50 });
        tour.Storypoints[1].Should().BeEquivalentTo(new { KeypointId = moved.Id, Kind = StorypointKind.OnTheWay, Name = "Kovačnica", Story = "Priča o kovačnici.", Location = onTheWay, RadiusMeters = 80 });
    }
}
