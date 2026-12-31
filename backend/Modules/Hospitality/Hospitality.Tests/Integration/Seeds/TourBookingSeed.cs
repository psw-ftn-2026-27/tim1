using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Hospitality.Tests.Integration.Seeds;

/// <summary>
/// Exploration's bookings with notices for <see cref="VenueSeed.Vidikovac"/>, counted from today in
/// Serbia because a departure can be booked at most seven days ahead. On
/// <see cref="TourSeed.VidikovacTrail"/> a group enters Vidikovac ten minutes after its departure
/// (Notices[0]) and the venue of another owner ten minutes later (Notices[1]). In three days the
/// groups enter Vidikovac at 10:10, 10:40 (cancelled) and 14:10.
/// </summary>
internal static class TourBookingSeed
{
    private static readonly TourBookingPlanner Planner = new(new DeparturePlanner());
    private static readonly List<VenueFacts> Venues =
    [
        new(VenueSeed.Vidikovac.Id, VenueSeed.Vidikovac.HourlyCapacity, true),
        new(TourSeed.OtherOwnersVenueId, 10, true)
    ];

    public static readonly DateOnly Today = Planner.DateOf(DateTime.UtcNow);

    public static readonly TourBooking PendingInTwoDays;
    public static readonly TourBooking AtTenInThreeDays;
    public static readonly TourBooking CancelledAtTenThirtyInThreeDays;
    public static readonly TourBooking AtTwoInThreeDays;
    public static readonly TourBooking LateInFiveDays;

    static TourBookingSeed()
    {
        PendingInTwoDays = Planner.Book(WellKnownUsers.Explorer, TourSeed.VidikovacTrail, null, TransportMode.Walking,
            Today.AddDays(2), new TimeOnly(10, 0), 2, Venues, [], DateTime.UtcNow, true);

        AtTenInThreeDays = Planner.Book(WellKnownUsers.Explorer, TourSeed.VidikovacTrail, null, TransportMode.Walking,
            Today.AddDays(3), new TimeOnly(10, 0), 2, Venues, [], DateTime.UtcNow, true);
        CancelledAtTenThirtyInThreeDays = Planner.Book(WellKnownUsers.SecondExplorer, TourSeed.VidikovacTrail, null, TransportMode.Walking,
            Today.AddDays(3), new TimeOnly(10, 30), 3, Venues, [], DateTime.UtcNow, true);
        CancelledAtTenThirtyInThreeDays.Cancel(DateTime.UtcNow);
        AtTwoInThreeDays = Planner.Book(WellKnownUsers.SecondExplorer, TourSeed.VidikovacTrail, null, TransportMode.Walking,
            Today.AddDays(3), new TimeOnly(14, 0), 4, Venues, [], DateTime.UtcNow, true);

        LateInFiveDays = Planner.Book(WellKnownUsers.Explorer, TourSeed.LateVidikovacTrail, null, TransportMode.Walking,
            Today.AddDays(5), new TimeOnly(22, 0), 2, Venues, [], DateTime.UtcNow, true);
    }

    public static TourBooking[] All => [PendingInTwoDays, AtTenInThreeDays, CancelledAtTenThirtyInThreeDays, AtTwoInThreeDays, LateInFiveDays];
}
