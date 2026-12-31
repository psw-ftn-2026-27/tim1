using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// Bookings of <see cref="TourSeed.PublishedVenueTrail"/>, counted from today in Serbia because a
/// departure can be booked at most seven days ahead. A group that leaves at 10:00 enters Skadarska
/// kuća at 10:00 and Kafeterija Gradski trg at 10:10; Konak Sirmijum is not premium and gets no
/// notice. The bookings of today are made as if at midnight, so their departure is still ahead.
/// </summary>
internal static class TourBookingSeed
{
    private static readonly TourBookingPlanner Planner = new(new DeparturePlanner());
    private static readonly Tour Trail = TourSeed.PublishedVenueTrail;
    private static readonly List<VenueFacts> Venues =
    [
        new(VenueSeed.SkadarskaKucaForFour.Id, VenueSeed.SkadarskaKucaForFour.HourlyCapacity, true),
        new(VenueSeed.KafeterijaTrgForFour.Id, VenueSeed.KafeterijaTrgForFour.HourlyCapacity, true),
        new(VenueSeed.KonakSirmijumForTen.Id, VenueSeed.KonakSirmijumForTen.HourlyCapacity, false)
    ];

    public static readonly DateOnly Today = Planner.DateOf(DateTime.UtcNow);

    public static readonly TourBooking ExplorersToday;
    public static readonly TourBooking SecondExplorersToday;
    public static readonly TourBooking FullAtTenInTwoDays;
    public static readonly TourBooking ExplorersInThreeDays;
    public static readonly TourBooking ExplorersRejectedInFourDays;

    static TourBookingSeed()
    {
        var midnight = Planner.ToUtc(Today, TimeOnly.MinValue);
        ExplorersToday = Planner.Book(WellKnownUsers.Explorer, Trail, null, TransportMode.Walking,
            Today, new TimeOnly(6, 0), 2, Venues, [], midnight, true);
        SecondExplorersToday = Planner.Book(WellKnownUsers.SecondExplorer, Trail, null, TransportMode.Walking,
            Today, new TimeOnly(7, 0), 2, Venues, [], midnight, true);

        FullAtTenInTwoDays = Planner.Book(WellKnownUsers.SecondExplorer, Trail, null, TransportMode.Walking,
            Today.AddDays(2), new TimeOnly(10, 0), 4, Venues, [], DateTime.UtcNow, true);

        ExplorersInThreeDays = Planner.Book(WellKnownUsers.Explorer, Trail, null, TransportMode.Walking,
            Today.AddDays(3), new TimeOnly(10, 0), 2, Venues, [], DateTime.UtcNow, true);

        ExplorersRejectedInFourDays = Planner.Book(WellKnownUsers.Explorer, Trail, null, TransportMode.Walking,
            Today.AddDays(4), new TimeOnly(10, 0), 2, Venues, [], DateTime.UtcNow, true);
        ExplorersRejectedInFourDays.RejectNotice(ExplorersRejectedInFourDays.Notices[0].Id, VenueSeed.SkadarskaKucaForFour.Id, DateTime.UtcNow);
    }

    public static TourBooking[] All => [ExplorersToday, SecondExplorersToday, FullAtTenInTwoDays, ExplorersInThreeDays, ExplorersRejectedInFourDays];
}
