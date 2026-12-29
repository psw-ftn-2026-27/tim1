using Exploration.Domain.AvailabilitySchedules;

namespace Exploration.Tests.Integration.Seeds;

internal static class AvailabilityScheduleSeed
{
    public static readonly AvailabilitySchedule ThreePointTrailWithFirstKeypointHours;
    public static readonly AvailabilitySchedule BelgradeFortressWithWeekdayHours;

    static AvailabilityScheduleSeed()
    {
        ThreePointTrailWithFirstKeypointHours = new AvailabilitySchedule(TourSeed.PublishedThreePointTrail.Id);
        ThreePointTrailWithFirstKeypointHours.SetKeypointAvailability(TourSeed.PublishedThreePointTrail,
            TourSeed.PublishedThreePointTrail.Keypoints[0].Id, false, 20,
            [new OpeningInterval(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(15, 0))],
            [new AvailabilityException(new DateOnly(2027, 1, 1), null, null)]);

        BelgradeFortressWithWeekdayHours = new AvailabilitySchedule(TourSeed.PublishedBelgradeFortress.Id);
        BelgradeFortressWithWeekdayHours.SetKeypointAvailability(TourSeed.PublishedBelgradeFortress,
            TourSeed.PublishedBelgradeFortress.Keypoints[0].Id, false, 15,
            [new OpeningInterval(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0)),
             new OpeningInterval(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            []);
    }

    public static AvailabilitySchedule[] All => [ThreePointTrailWithFirstKeypointHours, BelgradeFortressWithWeekdayHours];
}
