using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourScheduling;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourScheduling;

public class TourSchedulingCommandTests : BaseIntegrationTest
{
    private const string BookingsUrl = "/api/exploration/tour-bookings";
    private static readonly Guid TrailId = TourSeed.PublishedVenueTrail.Id;

    public TourSchedulingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Buyer_books_a_tour_and_the_booking_with_pending_notices_is_stored()
    {
        var date = TourBookingSeed.Today.AddDays(5);
        var departure = new TourBookingPlanner(new DeparturePlanner()).ToUtc(date, new TimeOnly(14, 0));
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(BookingsUrl, new BookTourDto(TrailId, date, new TimeOnly(14, 0), null, 2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.TourBookings.Single(booking => booking.TouristId == WellKnownUsers.Explorer && booking.Departure == departure);
        stored.People.Should().Be(2);
        stored.Notices.Select(notice => notice.VenueId).Should().Equal(VenueSeed.SkadarskaKucaForFour.Id, VenueSeed.KafeterijaTrgForFour.Id);
        stored.Notices.Should().OnlyContain(notice => notice.Status == NoticeStatus.Pending);
    }

    [Fact]
    public async Task Booking_when_a_venue_has_no_room_is_rejected_and_no_booking_is_made()
    {
        var count = BookingCount();
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(BookingsUrl,
            new BookTourDto(TrailId, TourBookingSeed.Today.AddDays(2), new TimeOnly(10, 0), null, 1));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        BookingCount().Should().Be(count);
    }

    [Fact]
    public async Task Tourist_who_did_not_buy_the_tour_cannot_book_it()
    {
        var count = BookingCount();
        var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");

        var response = await client.PostAsJsonAsync(BookingsUrl,
            new BookTourDto(TrailId, TourBookingSeed.Today.AddDays(5), new TimeOnly(14, 0), null, 2));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        BookingCount().Should().Be(count);
    }

    [Fact]
    public async Task Anonymous_user_cannot_book_a_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(BookingsUrl,
            new BookTourDto(TrailId, TourBookingSeed.Today.AddDays(5), new TimeOnly(14, 0), null, 2));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("venue")]
    [InlineData("administrator")]
    public async Task Only_an_explorer_can_book_a_tour(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PostAsJsonAsync(BookingsUrl,
            new BookTourDto(TrailId, TourBookingSeed.Today.AddDays(5), new TimeOnly(14, 0), null, 2));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cancelling_before_the_departure_stores_cancelled_notices()
    {
        var booking = TourBookingSeed.ExplorersInThreeDays;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{BookingsUrl}/{booking.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourBookings.Single(stored => stored.Id == booking.Id).Notices
            .Should().OnlyContain(notice => notice.Status == NoticeStatus.Cancelled);
    }

    [Fact]
    public async Task Anonymous_user_cannot_cancel_a_booking()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{BookingsUrl}/{TourBookingSeed.ExplorersInThreeDays.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("venue")]
    [InlineData("administrator")]
    public async Task Only_an_explorer_can_cancel_a_booking(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PostAsync($"{BookingsUrl}/{TourBookingSeed.ExplorersInThreeDays.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_declines_the_suggestion_and_it_is_remembered()
    {
        var booking = TourBookingSeed.ExplorersRejectedInFourDays;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{BookingsUrl}/{booking.Id}/decline-suggestion", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        context.TourBookings.Single(stored => stored.Id == booking.Id).SuggestionDeclined.Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_decline_a_suggestion()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"{BookingsUrl}/{TourBookingSeed.ExplorersRejectedInFourDays.Id}/decline-suggestion", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("venue")]
    [InlineData("administrator")]
    public async Task Only_an_explorer_can_decline_a_suggestion(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PostAsync($"{BookingsUrl}/{TourBookingSeed.ExplorersRejectedInFourDays.Id}/decline-suggestion", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private int BookingCount()
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        return context.TourBookings.Count();
    }
}
