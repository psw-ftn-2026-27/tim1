using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourStorypointTests
{
    private static readonly string LongDescription = new('o', 100);
    private static readonly Coordinate Place = new(45.15, 19.15);

    // Every keypoint has a storypoint of each kind: first the one at the keypoint, then the one on the way to it.
    private static Tour CreatePublishedTourWithSixStorypoints()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", LongDescription, TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, false, new Coordinate(45.0, 19.0));
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, false, new Coordinate(45.1, 19.1));
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, false, new Coordinate(45.2, 19.2));
        tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.AtKeypoint, "Uz prvu", "Priča uz prvu.", new Coordinate(45.01, 19.01), 50);
        tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.OnTheWay, "Ka prvoj", "Priča ka prvoj.", new Coordinate(44.95, 18.95), 60);
        tour.AddStorypoint(tour.Keypoints[1].Id, StorypointKind.AtKeypoint, "Uz drugu", "Priča uz drugu.", new Coordinate(45.11, 19.11), 70);
        tour.AddStorypoint(tour.Keypoints[1].Id, StorypointKind.OnTheWay, "Ka drugoj", "Priča ka drugoj.", new Coordinate(45.05, 19.05), 80);
        tour.AddStorypoint(tour.Keypoints[2].Id, StorypointKind.AtKeypoint, "Uz treću", "Priča uz treću.", new Coordinate(45.21, 19.21), 90);
        tour.AddStorypoint(tour.Keypoints[2].Id, StorypointKind.OnTheWay, "Ka trećoj", "Priča ka trećoj.", new Coordinate(45.15, 19.15), 100);
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);
        tour.Publish(0);
        return tour;
    }

    [Theory]
    [InlineData("", "Priča")]
    [InlineData("   ", "Priča")]
    [InlineData("Naziv", "")]
    [InlineData("Naziv", "   ")]
    public void Storypoint_without_a_name_or_a_story_is_rejected(string name, string story)
    {
        var tour = CreatePublishedTourWithSixStorypoints();

        var addition = () => tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.AtKeypoint, name, story, Place, 50);

        addition.Should().Throw<DomainException>();
        tour.Storypoints.Should().HaveCount(6);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(200)]
    public void Storypoint_radius_from_20_to_200_meters_is_accepted(int radiusMeters)
    {
        var tour = CreatePublishedTourWithSixStorypoints();

        tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, radiusMeters);

        tour.Storypoints[^1].RadiusMeters.Should().Be(radiusMeters);
    }

    [Theory]
    [InlineData(19)]
    [InlineData(201)]
    public void Storypoint_radius_outside_20_to_200_meters_is_rejected(int radiusMeters)
    {
        var tour = CreatePublishedTourWithSixStorypoints();

        var addition = () => tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, radiusMeters);

        addition.Should().Throw<DomainException>();
        tour.Storypoints.Should().HaveCount(6);
    }

    [Fact]
    public void Storypoint_cannot_belong_to_a_keypoint_that_is_not_on_the_tour()
    {
        var tour = CreatePublishedTourWithSixStorypoints();
        var storypoint = tour.Storypoints[0];
        var unknownKeypointId = Guid.NewGuid();

        var addition = () => tour.AddStorypoint(unknownKeypointId, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, 50);
        var change = () => tour.UpdateStorypoint(storypoint.Id, unknownKeypointId, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, 50);

        addition.Should().Throw<NotFoundException>();
        change.Should().Throw<NotFoundException>();
        tour.Storypoints.Should().HaveCount(6);
        storypoint.KeypointId.Should().Be(tour.Keypoints[0].Id);
    }

    [Fact]
    public void Storypoint_cannot_be_removed_from_a_published_tour_that_has_buyers()
    {
        var tour = CreatePublishedTourWithSixStorypoints();

        var removal = () => tour.RemoveStorypoint(tour.Storypoints[0].Id, true);

        removal.Should().Throw<DomainException>();
        tour.Storypoints.Should().HaveCount(6);
    }

    [Fact]
    public void Storypoints_of_an_archived_tour_cannot_be_added_changed_or_removed()
    {
        var tour = CreatePublishedTourWithSixStorypoints();
        var storypoint = tour.Storypoints[0];
        tour.Archive();

        var addition = () => tour.AddStorypoint(tour.Keypoints[0].Id, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, 50);
        var change = () => tour.UpdateStorypoint(storypoint.Id, tour.Keypoints[0].Id, StorypointKind.AtKeypoint, "Naziv", "Priča", Place, 50);
        var removal = () => tour.RemoveStorypoint(storypoint.Id, false);

        addition.Should().Throw<DomainException>();
        change.Should().Throw<DomainException>();
        removal.Should().Throw<DomainException>();
        tour.Storypoints.Should().HaveCount(6);
        storypoint.Name.Should().Be("Uz prvu");
    }

    [Fact]
    public void Removing_a_keypoint_deletes_its_storypoints_of_both_kinds_and_keeps_the_others_unchanged()
    {
        var tour = CreatePublishedTourWithSixStorypoints();
        var firstId = tour.Keypoints[0].Id;
        var thirdId = tour.Keypoints[2].Id;

        tour.RemoveKeypoint(tour.Keypoints[1].Id, false);

        tour.Storypoints.Should().HaveCount(4);
        tour.Storypoints[0].Should().BeEquivalentTo(new { KeypointId = firstId, Kind = StorypointKind.AtKeypoint, Name = "Uz prvu", Story = "Priča uz prvu.", Location = new Coordinate(45.01, 19.01), RadiusMeters = 50 });
        tour.Storypoints[1].Should().BeEquivalentTo(new { KeypointId = firstId, Kind = StorypointKind.OnTheWay, Name = "Ka prvoj", Story = "Priča ka prvoj.", Location = new Coordinate(44.95, 18.95), RadiusMeters = 60 });
        tour.Storypoints[2].Should().BeEquivalentTo(new { KeypointId = thirdId, Kind = StorypointKind.AtKeypoint, Name = "Uz treću", Story = "Priča uz treću.", Location = new Coordinate(45.21, 19.21), RadiusMeters = 90 });
        tour.Storypoints[3].Should().BeEquivalentTo(new { KeypointId = thirdId, Kind = StorypointKind.OnTheWay, Name = "Ka trećoj", Story = "Priča ka trećoj.", Location = new Coordinate(45.15, 19.15), RadiusMeters = 100 });
    }
}
