using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourTests
{
    private static readonly string LongDescription = new('o', 100);
    private static readonly GroupSize DefaultGroupSize = new(1, 10);

    private static Tour CreateTour(string description) =>
        new(WellKnownUsers.Explorer, "Šetnja tvrđavom", description, TourDifficulty.Easy, ["istorija"], DefaultGroupSize);

    private static void AddTwoKeypoints(Tour tour)
    {
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, false, new Coordinate(45.0, 19.0));
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, false, new Coordinate(45.1, 19.1));
    }

    private static void AddTwoKeypointsWithTimes(Tour tour)
    {
        AddTwoKeypoints(tour);
        tour.SetTransportTimes([new TransportTime(TransportMode.Car, [1800])]);
    }

    private static Tour CreatePublishedTour()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypointsWithTimes(tour);
        tour.Publish(0);
        return tour;
    }

    private static Tour CreateArchivedTour()
    {
        var tour = CreatePublishedTour();
        tour.Archive();
        return tour;
    }

    [Fact]
    public void Published_tour_is_archived_and_the_archiving_time_is_recorded()
    {
        var tour = CreatePublishedTour();

        tour.Archive();

        tour.Status.Should().Be(TourStatus.Archived);
        tour.ArchivedAt.Should().NotBeNull();
    }

    [Fact]
    public void Draft_tour_cannot_be_archived()
    {
        var tour = CreateTour(LongDescription);

        var archiving = () => tour.Archive();

        archiving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_tour_is_reactivated_and_the_archiving_time_is_cleared()
    {
        var tour = CreateArchivedTour();

        tour.Reactivate();

        tour.Status.Should().Be(TourStatus.Published);
        tour.ArchivedAt.Should().BeNull();
    }

    [Fact]
    public void Draft_tour_cannot_be_reactivated()
    {
        var tour = CreateTour(LongDescription);

        var reactivation = () => tour.Reactivate();

        reactivation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_tour_cannot_be_published_again()
    {
        var tour = CreateArchivedTour();

        var publishing = () => tour.Publish(0);

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archived_tour_cannot_get_a_transport_time()
    {
        var tour = CreateArchivedTour();

        var measuring = () => tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600])]);

        measuring.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_tour_starts_as_a_draft()
    {
        var tour = CreateTour(LongDescription);

        tour.Status.Should().Be(TourStatus.Draft);
        tour.PublishedAt.Should().BeNull();
        tour.TransportTimes.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void New_tour_requires_a_name(string name)
    {
        var creation = () => new Tour(WellKnownUsers.Explorer, name, "Opis ture.", TourDifficulty.Easy, ["istorija"], DefaultGroupSize);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void New_tour_requires_a_description(string description)
    {
        var creation = () => CreateTour(description);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_tour_requires_tags()
    {
        var creation = () => new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Opis ture.", TourDifficulty.Easy, [], DefaultGroupSize);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_has_one_time_per_transport_mode()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypoints(tour);

        var measuring = () => tour.SetTransportTimes([
            new TransportTime(TransportMode.Walking, [600]),
            new TransportTime(TransportMode.Walking, [900])]);

        measuring.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Every_leg_of_a_transport_time_must_take_a_positive_time(int seconds)
    {
        var creation = () => new TransportTime(TransportMode.Walking, [600, seconds]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Transport_time_requires_at_least_one_leg()
    {
        var creation = () => new TransportTime(TransportMode.Walking, []);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_measurement_replaces_every_earlier_time_and_its_total_is_rounded_to_minutes()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypointsWithTimes(tour);

        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [1530])]);

        tour.TransportTimes.Should().ContainSingle(time =>
            time.Transport == TransportMode.Walking && time.Minutes == 26 && time.LegSeconds!.SequenceEqual(new[] { 1530 }));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Transport_time_needs_exactly_one_leg_between_each_pair_of_keypoints(int legCount)
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypoints(tour);

        var measuring = () => tour.SetTransportTimes([
            new TransportTime(TransportMode.Walking, Enumerable.Repeat(600, legCount).ToList())]);

        measuring.Should().Throw<DomainException>();
    }

    [Fact]
    public void Measurement_without_any_transport_time_is_rejected()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypoints(tour);

        var measuring = () => tour.SetTransportTimes([]);

        measuring.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_with_fewer_than_two_keypoints_cannot_get_transport_times()
    {
        var tour = CreateTour(LongDescription);
        tour.AddKeypoint("Tačka", "Opis tačke.", Guid.NewGuid(), null, false, new Coordinate(45.0, 19.0));

        var measuring = () => tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600])]);

        measuring.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    public void Tour_is_published_when_all_rules_are_met(int price)
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypointsWithTimes(tour);

        tour.Publish(price);

        tour.Status.Should().Be(TourStatus.Published);
        tour.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void Tour_with_a_negative_price_cannot_be_published()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypointsWithTimes(tour);

        var publishing = () => tour.Publish(-10);

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_with_a_short_description_cannot_be_published()
    {
        var tour = CreateTour("Kratak opis.");
        AddTwoKeypointsWithTimes(tour);

        var publishing = () => tour.Publish(0);

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_without_a_transport_time_cannot_be_published()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypoints(tour);

        var publishing = () => tour.Publish(0);

        publishing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_tour_cannot_be_published_again()
    {
        var tour = CreateTour(LongDescription);
        AddTwoKeypointsWithTimes(tour);
        tour.Publish(0);

        var publishing = () => tour.Publish(0);

        publishing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Tour_with_fewer_than_two_keypoints_cannot_be_published(int keypointCount)
    {
        var tour = CreateTour(LongDescription);
        for (var index = 0; index < keypointCount; index++)
        {
            tour.AddKeypoint("Tačka", "Opis tačke.", Guid.NewGuid(), null, false, new Coordinate(45.0, 19.0));
        }

        var publishing = () => tour.Publish(0);

        publishing.Should().Throw<DomainException>();
    }
}
