using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourKeypointTests
{
    private static readonly string LongDescription = new('o', 100);
    private static readonly Coordinate Start = new(45.0, 19.0);
    private static readonly Coordinate Middle = new(45.1, 19.1);
    private static readonly Coordinate End = new(45.2, 19.0);

    private static Tour CreateDraftTour() =>
        new(WellKnownUsers.Explorer, "Šetnja tvrđavom", LongDescription, TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));

    private static Tour CreatePublishedTour()
    {
        var tour = CreateDraftTour();
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, false, Start);
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, false, End);
        tour.SetTransportTimes([new TransportTime(TransportMode.Car, [1800])]);
        tour.Publish(0);
        return tour;
    }

    private static Tour CreatePublishedTourWithThreeKeypoints()
    {
        var tour = CreatePublishedTour();
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, false, Middle);
        return tour;
    }

    private static Tour CreateArchivedTour()
    {
        var tour = CreatePublishedTour();
        tour.Archive();
        return tour;
    }

    [Fact]
    public void Keypoint_can_be_added_to_a_published_tour()
    {
        var tour = CreatePublishedTour();

        tour.AddKeypoint("Nova tačka", "Opis nove tačke.", Guid.NewGuid(), null, false, Middle);

        tour.Keypoints.Should().HaveCount(3);
    }

    [Fact]
    public void Keypoint_can_be_removed_from_a_published_tour_without_buyers()
    {
        var tour = CreatePublishedTourWithThreeKeypoints();
        var keypointId = tour.Keypoints[0].Id;

        tour.RemoveKeypoint(keypointId, false);

        tour.Keypoints.Should().NotContain(keypoint => keypoint.Id == keypointId);
    }

    [Fact]
    public void Keypoint_cannot_be_removed_from_a_published_tour_that_has_buyers()
    {
        var tour = CreatePublishedTourWithThreeKeypoints();

        var removal = () => tour.RemoveKeypoint(tour.Keypoints[0].Id, true);

        removal.Should().Throw<DomainException>();
        tour.Keypoints.Should().HaveCount(3);
    }

    [Fact]
    public void Published_tour_without_buyers_cannot_be_left_with_fewer_than_two_keypoints()
    {
        var tour = CreatePublishedTour();

        var removal = () => tour.RemoveKeypoint(tour.Keypoints[0].Id, false);

        removal.Should().Throw<DomainException>();
        tour.Keypoints.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Existing_secret_of_a_keypoint_cannot_be_emptied_in_a_tour_that_has_buyers(string? emptiedSecret)
    {
        var tour = CreateTourWithSecretKeypoint();

        var update = () => tour.UpdateKeypoint(tour.Keypoints[0].Id, "Prva tačka", "Opis prve tačke.", Guid.NewGuid(), emptiedSecret, Start, true);

        update.Should().Throw<DomainException>();
        tour.Keypoints[0].Secret.Should().Be("Tajna");
    }

    [Fact]
    public void Secret_can_be_added_to_a_keypoint_without_one_in_a_tour_that_has_buyers()
    {
        var tour = CreatePublishedTour();

        tour.UpdateKeypoint(tour.Keypoints[0].Id, "Prva tačka", "Opis prve tačke.", Guid.NewGuid(), "Nova tajna", Start, true);

        tour.Keypoints[0].Secret.Should().Be("Nova tajna");
    }

    [Fact]
    public void Keypoints_of_an_archived_tour_cannot_be_added_updated_or_removed_and_its_length_cannot_change()
    {
        var tour = CreateArchivedTour();
        var keypointId = tour.Keypoints[0].Id;
        var lengthBefore = tour.Length;

        var addition = () => tour.AddKeypoint("Nova tačka", "Opis nove tačke.", Guid.NewGuid(), null, false, Middle);
        var update = () => tour.UpdateKeypoint(keypointId, "Nov naziv", "Opis.", Guid.NewGuid(), null, Middle, false);
        var removal = () => tour.RemoveKeypoint(keypointId, false);
        var lengthChange = () => tour.SetLength(5);

        addition.Should().Throw<DomainException>();
        update.Should().Throw<DomainException>();
        removal.Should().Throw<DomainException>();
        lengthChange.Should().Throw<DomainException>();
        tour.Keypoints.Should().HaveCount(2);
        tour.Length.Should().Be(lengthBefore);
    }

    private static Tour CreateTourWithSecretKeypoint()
    {
        var tour = CreateDraftTour();
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), "Tajna", false, Start);
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, false, End);
        tour.SetTransportTimes([new TransportTime(TransportMode.Car, [1800])]);
        tour.Publish(0);
        return tour;
    }

    [Fact]
    public void Adding_a_keypoint_clears_the_measured_transport_times()
    {
        var tour = CreatePublishedTour();

        tour.AddKeypoint("Nova tačka", "Opis nove tačke.", Guid.NewGuid(), null, false, Middle);

        tour.TransportTimes.Should().BeEmpty();
    }

    [Fact]
    public void Removing_a_keypoint_clears_the_measured_transport_times()
    {
        var tour = CreatePublishedTour();
        tour.AddKeypoint("Nova tačka", "Opis nove tačke.", Guid.NewGuid(), null, false, Middle);
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);

        tour.RemoveKeypoint(tour.Keypoints[2].Id, false);

        tour.TransportTimes.Should().BeEmpty();
    }

    [Fact]
    public void Moving_a_keypoint_clears_the_measured_transport_times()
    {
        var tour = CreatePublishedTour();

        tour.UpdateKeypoint(tour.Keypoints[0].Id, "Prva tačka", "Opis prve tačke.", tour.Keypoints[0].ImageId, null, Middle, false);

        tour.TransportTimes.Should().BeEmpty();
    }

    [Fact]
    public void Changing_a_keypoint_without_moving_it_keeps_the_measured_transport_times()
    {
        var tour = CreatePublishedTour();

        tour.UpdateKeypoint(tour.Keypoints[0].Id, "Nov naziv", "Nov opis.", tour.Keypoints[0].ImageId, null, Start, false);

        tour.TransportTimes.Should().NotBeEmpty();
    }

    [Fact]
    public void Keypoint_visibility_can_be_changed_in_a_published_tour()
    {
        var tour = CreatePublishedTour();

        tour.SetKeypointVisibility(tour.Keypoints[0].Id, true);

        tour.Keypoints[0].PubliclyVisible.Should().BeTrue();
    }

    [Theory]
    [InlineData(-90.1, 0)]
    [InlineData(90.1, 0)]
    [InlineData(0, -180.1)]
    [InlineData(0, 180.1)]
    public void Coordinates_outside_the_allowed_range_are_rejected(double latitude, double longitude)
    {
        var creation = () => new Coordinate(latitude, longitude);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("", "Opis.", true)]
    [InlineData("Naziv", " ", true)]
    [InlineData("Naziv", "Opis.", false)]
    public void Keypoint_without_a_name_a_description_or_an_image_is_rejected(string name, string description, bool hasImage)
    {
        var tour = CreateDraftTour();
        var imageId = hasImage ? Guid.NewGuid() : Guid.Empty;

        var addition = () => tour.AddKeypoint(name, description, imageId, null, false, Start);

        addition.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_length_is_set_in_kilometers()
    {
        var tour = CreateDraftTour();

        tour.SetLength(12.5);

        tour.Length.Should().Be(12.5);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Tour_length_that_is_not_a_non_negative_number_is_rejected(double lengthKm)
    {
        var tour = CreateDraftTour();

        var change = () => tour.SetLength(lengthKm);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_length_cannot_be_set_in_an_archived_tour()
    {
        var tour = CreateArchivedTour();

        var change = () => tour.SetLength(5);

        change.Should().Throw<DomainException>();
    }

    [Fact]
    public void Keypoint_linked_to_a_premium_venue_keeps_the_venue()
    {
        var tour = CreatePublishedTour();
        var venueId = Guid.NewGuid();

        tour.LinkKeypointToVenue(tour.Keypoints[0].Id, venueId, true);

        tour.Keypoints[0].VenueId.Should().Be(venueId);
    }

    [Fact]
    public void Keypoint_linked_to_another_venue_keeps_only_the_other_venue()
    {
        var tour = CreatePublishedTour();
        var keypointId = tour.Keypoints[0].Id;
        var otherVenueId = Guid.NewGuid();
        tour.LinkKeypointToVenue(keypointId, Guid.NewGuid(), true);

        tour.LinkKeypointToVenue(keypointId, otherVenueId, true);

        tour.Keypoints[0].VenueId.Should().Be(otherVenueId);
    }

    [Fact]
    public void Keypoint_cannot_be_linked_to_a_venue_that_is_not_premium()
    {
        var tour = CreatePublishedTour();

        var link = () => tour.LinkKeypointToVenue(tour.Keypoints[0].Id, Guid.NewGuid(), false);

        link.Should().Throw<DomainException>();
        tour.Keypoints[0].VenueId.Should().BeNull();
    }

    [Fact]
    public void Keypoint_of_an_archived_tour_cannot_be_linked_to_a_venue()
    {
        var tour = CreateArchivedTour();

        var link = () => tour.LinkKeypointToVenue(tour.Keypoints[0].Id, Guid.NewGuid(), true);

        link.Should().Throw<DomainException>();
        tour.Keypoints[0].VenueId.Should().BeNull();
    }

    [Fact]
    public void Unlinked_keypoint_no_longer_has_a_venue()
    {
        var tour = CreatePublishedTour();
        var keypointId = tour.Keypoints[0].Id;
        tour.LinkKeypointToVenue(keypointId, Guid.NewGuid(), true);

        tour.UnlinkKeypointFromVenue(keypointId);

        tour.Keypoints[0].VenueId.Should().BeNull();
    }
}
