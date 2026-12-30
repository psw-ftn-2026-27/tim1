using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.AvailabilitySchedules;

public class DeparturePlannerTests
{
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateOnly Sunday = new(2027, 1, 3);
    private readonly DeparturePlanner _planner = new();

    // Three keypoints, ten minutes of walking between each.
    private static Tour CreateTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));
        tour.AddKeypoint("Trg", "Prva stanica.", Guid.NewGuid(), null, true, new Coordinate(45.25, 19.83));
        tour.AddKeypoint("Pekara", "Druga stanica.", Guid.NewGuid(), null, false, new Coordinate(45.26, 19.83));
        tour.AddKeypoint("Pijaca", "Treća stanica.", Guid.NewGuid(), null, false, new Coordinate(45.27, 19.83));
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);
        return tour;
    }

    // The bakery is open on Mondays from 08:00 to 12:00, with a 20-minute stay, and closed on Sundays.
    private static AvailabilitySchedule CreateSchedule(Tour tour, List<AvailabilityException>? exceptions = null)
    {
        var schedule = new AvailabilitySchedule(tour.Id);
        schedule.SetKeypointAvailability(tour, tour.Keypoints[1].Id, false, 20,
            [new OpeningInterval(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0))], exceptions ?? []);
        return schedule;
    }

    [Fact]
    public void Keypoint_open_for_the_whole_stay_is_visited_on_arrival()
    {
        var tour = CreateTour();

        var plan = _planner.Plan(tour, CreateSchedule(tour), TransportMode.Walking, Monday, new TimeOnly(9, 0));

        plan.Stops.Select(stop => stop.Status).Should().Equal(StopStatus.Open, StopStatus.Open, StopStatus.Open);
        plan.Stops.Select(stop => stop.ArrivalMinute).Should().Equal(540, 550, 580);
        plan.FinishMinute.Should().Be(580);
        plan.SkippedCount.Should().Be(0);
    }

    [Fact]
    public void Tourist_waits_for_an_opening_within_half_an_hour_and_the_wait_moves_the_next_arrivals()
    {
        var tour = CreateTour();

        var plan = _planner.Plan(tour, CreateSchedule(tour), TransportMode.Walking, Monday, new TimeOnly(7, 25));

        plan.Stops[1].Status.Should().Be(StopStatus.Waited);
        plan.Stops[1].WaitMinutes.Should().Be(25);
        plan.Stops[2].ArrivalMinute.Should().Be(8 * 60 + 20 + 10);
        plan.TotalWaitMinutes.Should().Be(25);
    }

    [Fact]
    public void Keypoint_that_opens_later_than_half_an_hour_is_skipped_without_a_stay()
    {
        var tour = CreateTour();

        var plan = _planner.Plan(tour, CreateSchedule(tour), TransportMode.Walking, Monday, new TimeOnly(7, 0));

        plan.Stops[1].Status.Should().Be(StopStatus.Skipped);
        plan.Stops[1].StayMinutes.Should().Be(0);
        plan.Stops[2].ArrivalMinute.Should().Be(7 * 60 + 20);
        plan.SkippedCount.Should().Be(1);
    }

    [Fact]
    public void Keypoint_that_closes_before_the_stay_ends_is_skipped()
    {
        var tour = CreateTour();

        var plan = _planner.Plan(tour, CreateSchedule(tour), TransportMode.Walking, Monday, new TimeOnly(11, 45));

        plan.Stops[1].Status.Should().Be(StopStatus.Skipped);
    }

    [Fact]
    public void Exception_replaces_the_weekly_hours_on_its_date()
    {
        var tour = CreateTour();
        var schedule = CreateSchedule(tour, [new AvailabilityException(Monday, null, null)]);

        var plan = _planner.Plan(tour, schedule, TransportMode.Walking, Monday, new TimeOnly(9, 0));

        plan.Stops[1].Status.Should().Be(StopStatus.Skipped);
    }

    [Fact]
    public void Tour_without_a_schedule_has_every_keypoint_open_even_after_midnight()
    {
        var tour = CreateTour();

        var plan = _planner.Plan(tour, null, TransportMode.Walking, Monday, new TimeOnly(23, 55));

        plan.SkippedCount.Should().Be(0);
        plan.FinishMinute.Should().Be(23 * 60 + 55 + 20);
    }

    [Fact]
    public void Plan_needs_measured_travel_times_for_the_transport()
    {
        var tour = CreateTour();

        var planning = () => _planner.Plan(tour, null, TransportMode.Car, Monday, new TimeOnly(9, 0));

        planning.Should().Throw<DomainException>();
    }

    [Fact]
    public void Walking_is_chosen_when_no_transport_is_requested()
    {
        _planner.ChooseTransport(CreateTour(), null).Should().Be(TransportMode.Walking);
    }

    [Fact]
    public void Recommended_window_is_the_longest_run_of_departures_without_a_skipped_keypoint()
    {
        var tour = CreateTour();

        var window = _planner.FindWindow(tour, CreateSchedule(tour), TransportMode.Walking, Monday);

        // 07:20 arrival at the bakery waits until 08:00; 11:30 arrival leaves at 11:50.
        window.Should().Be(new DepartureWindow(new TimeOnly(7, 30), new TimeOnly(11, 30)));
    }

    [Fact]
    public void Day_without_a_full_visit_has_no_window()
    {
        var tour = CreateTour();

        _planner.FindWindow(tour, CreateSchedule(tour), TransportMode.Walking, Sunday).Should().BeNull();
    }

    [Fact]
    public void Next_full_day_is_the_nearest_day_with_the_same_departure_and_no_skipped_keypoint()
    {
        var tour = CreateTour();

        var nextFullDay = _planner.FindNextFullDay(tour, CreateSchedule(tour), TransportMode.Walking, Sunday, new TimeOnly(9, 0));

        nextFullDay.Should().Be(Monday);
    }

    [Fact]
    public void Next_full_day_is_missing_when_no_day_of_the_next_week_works()
    {
        var tour = CreateTour();

        var nextFullDay = _planner.FindNextFullDay(tour, CreateSchedule(tour), TransportMode.Walking, Sunday, new TimeOnly(15, 0));

        nextFullDay.Should().BeNull();
    }

    [Fact]
    public void Estimate_adds_the_legs_and_the_stays_without_waiting()
    {
        var tour = CreateTour();

        _planner.EstimateMinutes(tour, CreateSchedule(tour), TransportMode.Walking).Should().Be(20 + 20);
    }

    [Fact]
    public void Tour_without_measured_legs_has_no_default_transport()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));

        _planner.DefaultTransport(tour).Should().BeNull();
    }

    [Fact]
    public void Best_departures_join_neighbouring_days_with_the_same_window_from_monday_to_sunday()
    {
        var tour = CreateTour();

        var runs = _planner.FindBestDepartures(tour, CreateSchedule(tour), TransportMode.Walking, Sunday);

        runs.Should().Equal(
            new WeekdayRun(DayOfWeek.Monday, DayOfWeek.Monday, new DepartureWindow(new TimeOnly(7, 30), new TimeOnly(11, 30))),
            new WeekdayRun(DayOfWeek.Tuesday, DayOfWeek.Sunday, null));
    }

    [Fact]
    public void Best_departures_count_the_exceptions_of_the_coming_days()
    {
        var tour = CreateTour();
        var schedule = CreateSchedule(tour, [new AvailabilityException(Monday, null, null)]);

        var runs = _planner.FindBestDepartures(tour, schedule, TransportMode.Walking, Sunday);

        runs.Should().Equal(new WeekdayRun(DayOfWeek.Monday, DayOfWeek.Sunday, null));
    }

    [Fact]
    public void Tour_whose_keypoints_are_always_open_has_no_opening_hours()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);
        schedule.SetKeypointAvailability(tour, tour.Keypoints[0].Id, true, 10, [], []);

        _planner.HasOpeningHours(tour, schedule).Should().BeFalse();
        _planner.HasOpeningHours(tour, CreateSchedule(tour)).Should().BeTrue();
    }

    [Fact]
    public void Tour_fits_a_slot_without_a_skipped_keypoint_and_reports_the_wait()
    {
        var tour = CreateTour();

        var wait = _planner.WaitInSlot(tour, CreateSchedule(tour), new VisitSlot(Monday, new TimeOnly(7, 25), null));

        wait.Should().Be(25);
    }

    [Fact]
    public void Tour_that_skips_a_keypoint_does_not_fit_the_slot()
    {
        var tour = CreateTour();

        var wait = _planner.WaitInSlot(tour, CreateSchedule(tour), new VisitSlot(Sunday, new TimeOnly(9, 0), null));

        wait.Should().BeNull();
    }

    [Fact]
    public void Tour_with_opening_hours_does_not_fit_a_slot_for_a_transport_it_has_not_measured()
    {
        var tour = CreateTour();

        var wait = _planner.WaitInSlot(tour, CreateSchedule(tour), new VisitSlot(Monday, new TimeOnly(9, 0), TransportMode.Car));

        wait.Should().BeNull();
    }

    [Fact]
    public void Tour_without_opening_hours_always_fits_without_waiting()
    {
        var tour = CreateTour();

        var wait = _planner.WaitInSlot(tour, null, new VisitSlot(Sunday, new TimeOnly(23, 0), TransportMode.Car));

        wait.Should().Be(0);
    }

    [Fact]
    public void Visit_time_requires_a_day_and_a_departure()
    {
        var creation = () => new VisitSlot(Monday, null, null);

        creation.Should().Throw<DomainException>();
    }
}
