using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.AvailabilitySchedules;

public class AvailabilityScheduleTests
{
    private static readonly TimeOnly Eight = new(8, 0);
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly TimeOnly Three = new(15, 0);

    private static Tour CreateTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Gastro šetnja", new string('o', 100), TourDifficulty.Easy, ["gastronomija"], new GroupSize(1, 10));
        tour.AddKeypoint("Pekara", "Prva stanica.", Guid.NewGuid(), null, true, new Coordinate(45.0, 19.0));
        tour.AddKeypoint("Pijaca", "Druga stanica.", Guid.NewGuid(), null, false, new Coordinate(45.1, 19.1));
        return tour;
    }

    private static Tour CreateArchivedTour()
    {
        var tour = CreateTour();
        tour.SetTransportTimes([new TransportTime(TransportMode.Walking, [600])]);
        tour.Publish(0);
        tour.Archive();
        return tour;
    }

    private static void SetHours(AvailabilitySchedule schedule, Tour tour, List<OpeningInterval> weeklyHours,
        List<AvailabilityException>? exceptions = null, int stayMinutes = 15)
    {
        schedule.SetKeypointAvailability(tour, tour.Keypoints[0].Id, false, stayMinutes, weeklyHours, exceptions ?? []);
    }

    [Fact]
    public void Keypoint_gets_opening_hours_and_a_new_entry_replaces_the_old_one()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);
        SetHours(schedule, tour, [new OpeningInterval(DayOfWeek.Monday, Eight, Noon)]);

        SetHours(schedule, tour, [new OpeningInterval(DayOfWeek.Tuesday, Noon, Three)], stayMinutes: 30);

        schedule.Keypoints.Should().ContainSingle();
        var availability = schedule.Keypoints[0];
        availability.StayMinutes.Should().Be(30);
        availability.WeeklyHours.Should().Equal(new OpeningInterval(DayOfWeek.Tuesday, Noon, Three));
    }

    [Fact]
    public void Opening_interval_must_start_before_it_ends()
    {
        var creation = () => new OpeningInterval(DayOfWeek.Monday, Noon, Eight);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Overlapping_intervals_of_the_same_day_are_rejected()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        var setting = () => SetHours(schedule, tour, [
            new OpeningInterval(DayOfWeek.Monday, Eight, Three),
            new OpeningInterval(DayOfWeek.Monday, Noon, new TimeOnly(18, 0))]);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Interval_may_start_when_the_previous_one_ends_and_other_days_do_not_overlap()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        SetHours(schedule, tour, [
            new OpeningInterval(DayOfWeek.Monday, Eight, Noon),
            new OpeningInterval(DayOfWeek.Monday, Noon, Three),
            new OpeningInterval(DayOfWeek.Tuesday, Eight, Three)]);

        schedule.Keypoints[0].WeeklyHours.Should().HaveCount(3);
    }

    [Fact]
    public void Keypoint_has_only_one_exception_per_date()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);
        var newYear = new DateOnly(2027, 1, 1);

        var setting = () => SetHours(schedule, tour, [], [
            new AvailabilityException(newYear, null, null),
            new AvailabilityException(newYear, Eight, Noon)]);

        setting.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(8, null)]
    [InlineData(null, 12)]
    [InlineData(12, 8)]
    public void Exception_is_either_closed_or_a_valid_interval(int? fromHour, int? toHour)
    {
        TimeOnly? from = fromHour is null ? null : new TimeOnly(fromHour.Value, 0);
        TimeOnly? to = toHour is null ? null : new TimeOnly(toHour.Value, 0);

        var creation = () => new AvailabilityException(new DateOnly(2027, 1, 1), from, to);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(241)]
    public void Stay_outside_zero_to_four_hours_is_rejected(int stayMinutes)
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        var setting = () => SetHours(schedule, tour, [], stayMinutes: stayMinutes);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Keypoint_that_is_always_open_has_no_opening_hours()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        var setting = () => schedule.SetKeypointAvailability(tour, tour.Keypoints[0].Id, true, 5,
            [new OpeningInterval(DayOfWeek.Monday, Eight, Noon)], []);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Opening_hours_of_an_archived_tour_cannot_be_changed()
    {
        var tour = CreateArchivedTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        var setting = () => SetHours(schedule, tour, [new OpeningInterval(DayOfWeek.Monday, Eight, Noon)]);

        setting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Opening_hours_are_set_only_for_a_keypoint_of_the_tour()
    {
        var tour = CreateTour();
        var schedule = new AvailabilitySchedule(tour.Id);

        var setting = () => schedule.SetKeypointAvailability(tour, Guid.NewGuid(), true, 0, [], []);

        setting.Should().Throw<NotFoundException>();
    }
}
