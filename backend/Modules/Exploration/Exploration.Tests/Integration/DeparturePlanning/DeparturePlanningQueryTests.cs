using System.Net;
using System.Net.Http.Json;
using Exploration.Application.DeparturePlanning;
using Exploration.Application.TourBookings;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.DeparturePlanning;

// The seeded trail walks 30 minutes between keypoints; its first keypoint is open on Mondays
// from 08:00 to 15:00 with a 20-minute stay, and the other two are always open.
public class DeparturePlanningQueryTests : BaseIntegrationTest
{
    private static readonly Tour Trail = TourSeed.PublishedThreePointTrail;

    public DeparturePlanningQueryTests(ExplorationApiFactory factory) : base(factory) { }

    private static string PlanUrl(Guid tourId, string date, string departure, string? transport = null) =>
        $"/api/exploration/tours/{tourId}/departure-plan?date={date}&departure={departure}"
        + (transport is null ? "" : $"&transport={transport}");

    [Fact]
    public async Task Author_gets_the_plan_of_a_monday_morning_with_every_keypoint_named()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var plan = (await client.GetFromJsonAsync<DeparturePlanDto>(PlanUrl(Trail.Id, "2027-01-04", "09:00"), JsonOptions))!;

        plan.Transport.Should().Be(TransportMode.Walking);
        plan.MeasuredTransports.Should().Equal(TransportMode.Walking);
        plan.Stops.Select(stop => stop.Name).Should().Equal(Trail.Keypoints.Select(keypoint => keypoint.Name));
        plan.Stops.Select(stop => stop.ArrivalMinute).Should().Equal(540, 590, 620);
        plan.Stops.Should().OnlyContain(stop => stop.Status == StopStatus.Open);
        plan.Stops[0].OpenPeriods.Should().Equal(new OpenPeriodDto(new TimeOnly(8, 0), new TimeOnly(15, 0)));
        plan.FinishMinute.Should().Be(620);
        plan.Window.Should().Be(new DepartureWindowDto(new TimeOnly(7, 30), new TimeOnly(14, 30)));
        plan.NextFullDay.Should().BeNull();
        plan.Area.RadiusMeters.Should().BeGreaterThan(Tour.AreaMarginMeters);
    }

    [Fact]
    public async Task Plan_of_a_day_when_a_keypoint_is_closed_points_to_the_nearest_full_day()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var plan = (await client.GetFromJsonAsync<DeparturePlanDto>(PlanUrl(Trail.Id, "2027-01-03", "09:00"), JsonOptions))!;

        plan.SkippedCount.Should().Be(1);
        plan.Stops[0].Status.Should().Be(StopStatus.Skipped);
        plan.Window.Should().BeNull();
        plan.NextFullDay.Should().Be(new DateOnly(2027, 1, 4));
    }

    [Fact]
    public async Task User_who_did_not_buy_the_tour_sees_only_the_public_keypoint_names()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var plan = (await client.GetFromJsonAsync<DeparturePlanDto>(PlanUrl(Trail.Id, "2027-01-04", "09:00"), JsonOptions))!;

        plan.Stops.Select(stop => stop.Name).Should().Equal(Trail.Keypoints[0].Name, null, null);
        plan.Stops.Select(stop => stop.Position).Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task Plan_for_a_transport_the_tour_has_not_measured_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(PlanUrl(Trail.Id, "2027-01-04", "09:00", "Car"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Explorer_cannot_plan_another_authors_draft()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(PlanUrl(TourSeed.DraftWithKeypoints.Id, "2027-01-04", "09:00"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_get_a_plan()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(PlanUrl(Trail.Id, "2027-01-04", "09:00"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Plan_with_a_number_of_people_shows_the_venue_without_room_and_a_suggestion()
    {
        var date = TourBookingSeed.Today.AddDays(2);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var plan = (await client.GetFromJsonAsync<DeparturePlanDto>(
            PlanUrl(TourSeed.PublishedVenueTrail.Id, date.ToString("yyyy-MM-dd"), "10:00") + "&people=1", JsonOptions))!;

        plan.VenueStops.Should().Contain(new VenueStopDto(1, VenueSeed.SkadarskaKucaForFour.Name, 600, false));
        plan.Suggestion.Should().Be(new SuggestedDepartureDto(date, new TimeOnly(11, 0)));
        plan.IsBuyer.Should().BeTrue();
    }
}
