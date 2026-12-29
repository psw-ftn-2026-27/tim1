using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourPreviewTests
{
    private static readonly Guid Stranger = Guid.NewGuid();

    private static Tour CreateDraftTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", new string('o', 100), TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, true, new Coordinate(45.0, 19.0));
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), "Tajna druge tačke", false, new Coordinate(45.1, 19.1));
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, true, new Coordinate(45.2, 19.2));
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [900, 900])]);
        return tour;
    }

    private static Tour CreatePublishedTour()
    {
        var tour = CreateDraftTour();
        tour.Publish(0);
        return tour;
    }

    private static Tour CreateArchivedTour()
    {
        var tour = CreatePublishedTour();
        tour.Archive();
        return tour;
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void Draft_tour_can_be_previewed_only_by_its_author(bool isAuthor, bool hasPurchased, bool expected)
    {
        var tour = CreateDraftTour();
        var userId = isAuthor ? tour.AuthorId : Stranger;

        var canPreview = tour.CanBePreviewedBy(userId, hasPurchased);

        canPreview.Should().Be(expected);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Archived_tour_can_be_previewed_only_by_its_author_and_buyers(bool isAuthor, bool hasPurchased, bool expected)
    {
        var tour = CreateArchivedTour();
        var userId = isAuthor ? tour.AuthorId : Stranger;

        var canPreview = tour.CanBePreviewedBy(userId, hasPurchased);

        canPreview.Should().Be(expected);
    }

    [Fact]
    public void Published_tour_can_be_previewed_by_anyone()
    {
        var tour = CreatePublishedTour();

        var canPreview = tour.CanBePreviewedBy(Stranger, false);

        canPreview.Should().BeTrue();
    }

    [Fact]
    public void Non_buyer_sees_only_publicly_visible_keypoints_with_their_position_in_the_whole_tour()
    {
        var tour = CreatePublishedTour();

        var visible = tour.KeypointsVisibleTo(Stranger, false);

        visible.Select(item => item.Keypoint.Id).Should().Equal(tour.Keypoints[0].Id, tour.Keypoints[2].Id);
        visible.Select(item => item.Position).Should().Equal(1, 3);
    }

    [Fact]
    public void Buyer_sees_every_keypoint_in_the_order_of_the_tour()
    {
        var tour = CreatePublishedTour();

        var visible = tour.KeypointsVisibleTo(Stranger, true);

        visible.Select(item => item.Keypoint.Id).Should().Equal(tour.Keypoints.Select(keypoint => keypoint.Id));
        visible.Select(item => item.Position).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Author_sees_every_keypoint_in_the_order_of_the_tour()
    {
        var tour = CreateDraftTour();

        var visible = tour.KeypointsVisibleTo(tour.AuthorId, false);

        visible.Select(item => item.Keypoint.Id).Should().Equal(tour.Keypoints.Select(keypoint => keypoint.Id));
        visible.Select(item => item.Position).Should().Equal(1, 2, 3);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Secrets_are_seen_only_by_the_author(bool isAuthor, bool expected)
    {
        var tour = CreatePublishedTour();
        var userId = isAuthor ? tour.AuthorId : Stranger;

        var canSee = tour.CanSeeSecrets(userId);

        canSee.Should().Be(expected);
    }
}
