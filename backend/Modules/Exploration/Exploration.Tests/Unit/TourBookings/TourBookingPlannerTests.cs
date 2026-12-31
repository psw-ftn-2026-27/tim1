using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourBookings;

// The tour walks ten minutes from the square to a restaurant and ten more to a tavern, so a group
// that leaves at 10:00 enters the restaurant at 10:10 and the tavern at 10:20, Serbian time.
public class TourBookingPlannerTests
{
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateTime SundayNoon = new(2027, 1, 3, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Restaurant = Guid.NewGuid();
    private static readonly Guid Tavern = Guid.NewGuid();
    private readonly TourBookingPlanner _planner = new(new DeparturePlanner());

    private static Tour CreateTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));
        tour.AddKeypoint("Trg", "Prva stanica.", Guid.NewGuid(), null, true, new Coordinate(45.25, 19.83));
        tour.AddKeypoint("Restoran", "Druga stanica.", Guid.NewGuid(), null, false, new Coordinate(45.26, 19.83));
        tour.AddKeypoint("Kafana", "Treća stanica.", Guid.NewGuid(), null, false, new Coordinate(45.27, 19.83));
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);
        tour.LinkKeypointToVenue(tour.Keypoints[1].Id, Restaurant, true);
        tour.LinkKeypointToVenue(tour.Keypoints[2].Id, Tavern, true);
        return tour;
    }

    // The restaurant opens on Mondays at 14:05 and the stay there is twenty minutes.
    private static AvailabilitySchedule CreateLateRestaurantSchedule(Tour tour)
    {
        var schedule = new AvailabilitySchedule(tour.Id);
        schedule.SetKeypointAvailability(tour, tour.Keypoints[1].Id, false, 20,
            [new OpeningInterval(DayOfWeek.Monday, new TimeOnly(14, 5), new TimeOnly(20, 0))], []);
        return schedule;
    }

    private static List<VenueFacts> Venues(int? restaurantCapacity, int? tavernCapacity = 10, bool tavernIsPremium = true)
    {
        return [new VenueFacts(Restaurant, restaurantCapacity, true), new VenueFacts(Tavern, tavernCapacity, tavernIsPremium)];
    }

    private TourBooking Book(Tour tour, TimeOnly departure, int people, List<VenueFacts> venues, List<TourBooking> bookings,
        AvailabilitySchedule? schedule = null, DateTime? now = null)
    {
        return _planner.Book(WellKnownUsers.Explorer, tour, schedule, TransportMode.Walking, Monday, departure, people,
            venues, bookings, now ?? SundayNoon, true);
    }

    [Fact]
    public void Group_that_fills_a_venue_exactly_to_its_capacity_is_booked()
    {
        var tour = CreateTour();
        var earlier = Book(tour, new TimeOnly(10, 0), 2, Venues(4), []);

        var booking = Book(tour, new TimeOnly(10, 15), 2, Venues(4), [earlier]);

        booking.Notices.Select(notice => notice.Status).Should().Equal(NoticeStatus.Pending, NoticeStatus.Pending);
    }

    [Fact]
    public void Group_that_would_exceed_the_capacity_by_one_person_together_with_the_announced_ones_is_not_booked()
    {
        var tour = CreateTour();
        var earlier = Book(tour, new TimeOnly(10, 0), 2, Venues(4), []);

        var booking = () => Book(tour, new TimeOnly(10, 15), 3, Venues(4), [earlier]);

        booking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Venue_without_an_entered_capacity_has_no_room()
    {
        var tour = CreateTour();

        var booking = () => Book(tour, new TimeOnly(10, 0), 1, Venues(null), []);

        booking.Should().Throw<DomainException>();
    }

    [Fact]
    public void When_one_of_two_venues_has_no_room_the_booking_is_not_made_for_either()
    {
        var tour = CreateTour();

        var booking = () => Book(tour, new TimeOnly(10, 0), 1, Venues(4, tavernCapacity: 0), []);

        booking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Venue_whose_owner_is_not_premium_gets_no_notice()
    {
        var tour = CreateTour();

        var booking = Book(tour, new TimeOnly(10, 0), 1, Venues(4, tavernIsPremium: false), []);

        booking.Notices.Select(notice => notice.VenueId).Should().Equal(Restaurant);
    }

    [Fact]
    public void Departure_at_which_the_tour_skips_a_keypoint_is_rejected()
    {
        var tour = CreateTour();

        var booking = () => Book(tour, new TimeOnly(10, 0), 1, Venues(4), [], CreateLateRestaurantSchedule(tour));

        booking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Group_counts_in_the_hour_it_enters_and_not_in_the_hour_it_arrives()
    {
        var tour = CreateTour();
        var schedule = CreateLateRestaurantSchedule(tour);
        var fullAtTwo = Book(tour, new TimeOnly(14, 0), 4, Venues(4), [], schedule);

        var booking = () => Book(tour, new TimeOnly(13, 40), 1, Venues(4), [fullAtTwo], schedule);

        booking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Expired_and_cancelled_notices_take_no_room()
    {
        var tour = CreateTour();
        var expired = Book(tour, new TimeOnly(10, 0), 4, Venues(4), []);
        var cancelled = Book(tour, new TimeOnly(10, 30), 4, Venues(4), []);
        cancelled.Cancel(SundayNoon);
        var halfPastTen = _planner.ToUtc(Monday, new TimeOnly(10, 30));

        var booking = Book(tour, new TimeOnly(10, 35), 4, Venues(4), [expired, cancelled], now: halfPastTen);

        booking.Notices.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("10:00", "2027-01-04", "11:00")]
    [InlineData("21:00", "2027-01-05", "06:00")]
    public void Suggestion_is_the_first_departure_with_room_on_the_same_day_in_steps_of_fifteen_minutes_otherwise_the_first_of_the_next_day(
        string requested, string expectedDate, string expectedDeparture)
    {
        var tour = CreateTour();
        var fullAtTen = Book(tour, new TimeOnly(10, 0), 4, Venues(4), []);
        var fullAtNine = Book(tour, new TimeOnly(21, 0), 4, Venues(4), []);
        var fullAtTenInTheEvening = Book(tour, new TimeOnly(22, 0), 4, Venues(4), []);

        var suggestion = _planner.FindSuggestion(tour, null, TransportMode.Walking, Monday, TimeOnly.Parse(requested), 1,
            Venues(4), [fullAtTen, fullAtNine, fullAtTenInTheEvening], SundayNoon);

        suggestion.Should().Be(new SuggestedDeparture(DateOnly.Parse(expectedDate), TimeOnly.Parse(expectedDeparture)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Number_of_people_outside_the_group_size_of_the_tour_is_rejected(int people)
    {
        var tour = CreateTour();

        var booking = () => Book(tour, new TimeOnly(10, 0), people, Venues(20), []);

        booking.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("2027-01-03", "10:00")]
    [InlineData("2027-01-11", "10:00")]
    [InlineData("2027-01-04", "22:15")]
    public void Departure_in_the_past_more_than_seven_days_ahead_or_outside_six_to_twenty_two_is_rejected(string date, string departure)
    {
        var tour = CreateTour();

        var booking = () => _planner.Book(WellKnownUsers.Explorer, tour, null, TransportMode.Walking, DateOnly.Parse(date),
            TimeOnly.Parse(departure), 1, Venues(4), [], SundayNoon, true);

        booking.Should().Throw<DomainException>();
    }
}
