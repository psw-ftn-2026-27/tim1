using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourBookings;

// The booked tour leads from the square to a restaurant and then to a tavern, both premium.
public class TourBookingTests
{
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateTime SundayNoon = new(2027, 1, 3, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Restaurant = Guid.NewGuid();
    private static readonly Guid Tavern = Guid.NewGuid();

    private static (Tour Tour, TourBooking Booking) CreateBooking()
    {
        return CreateBooking(Tavern);
    }

    // The third keypoint is linked to the given venue, which may also be the restaurant.
    private static (Tour Tour, TourBooking Booking) CreateBooking(Guid thirdVenue)
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));
        tour.AddKeypoint("Trg", "Prva stanica.", Guid.NewGuid(), null, true, new Coordinate(45.25, 19.83));
        tour.AddKeypoint("Restoran", "Druga stanica.", Guid.NewGuid(), null, false, new Coordinate(45.26, 19.83));
        tour.AddKeypoint("Kafana", "Treća stanica.", Guid.NewGuid(), null, false, new Coordinate(45.27, 19.83));
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);
        tour.LinkKeypointToVenue(tour.Keypoints[1].Id, Restaurant, true);
        tour.LinkKeypointToVenue(tour.Keypoints[2].Id, thirdVenue, true);

        var booking = new TourBookingPlanner(new DeparturePlanner()).Book(WellKnownUsers.Explorer, tour, null, TransportMode.Walking,
            Monday, new TimeOnly(10, 0), 2, [new VenueFacts(Restaurant, 10, true), new VenueFacts(thirdVenue, 10, true)], [], SundayNoon, true);
        return (tour, booking);
    }

    [Theory]
    [InlineData(false, NoticeStatus.Expired)]
    [InlineData(true, NoticeStatus.Pending)]
    public void Notice_half_an_hour_after_the_departure_has_expired_only_when_the_session_has_not_started(bool sessionStarted, NoticeStatus expected)
    {
        var (_, booking) = CreateBooking();
        if (sessionStarted)
        {
            booking.StartSession();
        }

        var status = booking.NoticeStatusAt(booking.Notices[0], booking.Departure.AddMinutes(30));

        status.Should().Be(expected);
    }

    [Fact]
    public void When_a_venue_rejects_its_notice_every_other_notice_of_the_booking_is_cancelled()
    {
        var (_, booking) = CreateBooking();

        booking.RejectNotice(booking.Notices[0].Id, Restaurant, SundayNoon);

        booking.Notices.Select(notice => notice.Status).Should().Equal(NoticeStatus.Rejected, NoticeStatus.Cancelled);
    }

    [Fact]
    public void Abandoning_the_tour_cancels_only_the_notices_of_the_venues_not_reached()
    {
        var (tour, booking) = CreateBooking();

        booking.AbandonTour([tour.Keypoints[0].Id, tour.Keypoints[1].Id]);

        booking.Notices.Select(notice => notice.Status).Should().Equal(NoticeStatus.Pending, NoticeStatus.Cancelled);
    }

    [Fact]
    public void Cancelling_after_the_departure_is_rejected()
    {
        var (_, booking) = CreateBooking();

        var cancelling = () => booking.Cancel(booking.Departure);

        cancelling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Booking_whose_suggestion_the_tourist_declined_offers_no_new_suggestion()
    {
        var (_, booking) = CreateBooking();
        booking.RejectNotice(booking.Notices[0].Id, Restaurant, SundayNoon);
        booking.DeclineSuggestion();

        var offers = booking.OffersSuggestion(SundayNoon);

        offers.Should().BeFalse();
    }

    [Fact]
    public void When_a_booking_has_two_notices_for_the_same_venue_confirming_one_leaves_the_other_pending()
    {
        var (_, booking) = CreateBooking(Restaurant);

        booking.ConfirmNotice(booking.Notices[1].Id, Restaurant, SundayNoon);

        booking.Notices.Select(notice => notice.Status).Should().Equal(NoticeStatus.Pending, NoticeStatus.Confirmed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Venue_can_neither_confirm_nor_reject_a_notice_of_another_venue(bool confirming)
    {
        var (_, booking) = CreateBooking();
        var tavernNotice = booking.Notices[1].Id;
        Action<Guid, Guid, DateTime> decide = confirming ? booking.ConfirmNotice : booking.RejectNotice;

        var deciding = () => decide(tavernNotice, Restaurant, SundayNoon);

        deciding.Should().Throw<NotFoundException>();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Notice_that_is_not_pending_or_whose_departure_has_come_is_not_confirmed(bool cancelled, bool atDeparture)
    {
        var (_, booking) = CreateBooking();
        if (cancelled)
        {
            booking.Cancel(SundayNoon);
        }
        var now = atDeparture ? booking.Departure : SundayNoon;

        var confirming = () => booking.ConfirmNotice(booking.Notices[0].Id, Restaurant, now);

        confirming.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void Owner_can_still_decide_only_about_a_pending_notice_before_the_departure(bool confirmed, bool atDeparture, bool expected)
    {
        var (_, booking) = CreateBooking();
        if (confirmed)
        {
            booking.ConfirmNotice(booking.Notices[0].Id, Restaurant, SundayNoon);
        }
        var now = atDeparture ? booking.Departure : SundayNoon;

        var canBeDecided = booking.CanBeDecided(booking.Notices[0], now);

        canBeDecided.Should().Be(expected);
    }
}
