using Exploration.Domain.Tours;
using Shared.Tests;

namespace Hospitality.Tests.Integration.Seeds;

/// <summary>
/// Exploration's tours whose keypoints are at venues, built from Exploration's public domain types
/// and written into Exploration's database by <see cref="BaseIntegrationTest"/>, so the notices
/// have a tour name. The venue of another owner is known to Exploration by ID only; no test signs
/// in as its owner.
/// </summary>
internal static class TourSeed
{
    public static readonly Guid OtherOwnersVenueId = Guid.Parse("7a000000-0000-0000-0000-000000000001");

    public static readonly Tour VidikovacTrail;
    public static readonly Tour LateVidikovacTrail;

    static TourSeed()
    {
        // Ten minutes of walking to Vidikovac, then ten more to the venue of another owner.
        VidikovacTrail = new(WellKnownUsers.Explorer, "Fruškogorska staza", "Staza od Iriga do restorana Vidikovac na Iriškom vencu, pa dalje do još jednog lokala, sa zakazanim ulaskom u svaki lokal.", TourDifficulty.Easy, ["hrana"], new GroupSize(1, 10));
        VidikovacTrail.AddKeypoint("Početak", "Polazna tačka ture.", Guid.NewGuid(), null, true, new Coordinate(45.1600, 19.8500));
        VidikovacTrail.AddKeypoint("Vidikovac", "Ručak u restoranu.", Guid.NewGuid(), null, false, new Coordinate(45.1557, 19.8450));
        VidikovacTrail.AddKeypoint("Drugi lokal", "Kafa posle ručka.", Guid.NewGuid(), null, false, new Coordinate(45.1500, 19.8400));
        VidikovacTrail.LinkKeypointToVenue(VidikovacTrail.Keypoints[1].Id, VenueSeed.Vidikovac.Id, true);
        VidikovacTrail.LinkKeypointToVenue(VidikovacTrail.Keypoints[2].Id, OtherOwnersVenueId, true);
        VidikovacTrail.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);

        // Two and a half hours of walking to Vidikovac, so a departure at 22:00 enters at 00:30.
        LateVidikovacTrail = new(WellKnownUsers.Explorer, "Noćna staza", "Duga noćna staza preko Fruške gore koja se završava kasnom večerom u restoranu Vidikovac na Iriškom vencu.", TourDifficulty.Moderate, ["hrana"], new GroupSize(1, 10));
        LateVidikovacTrail.AddKeypoint("Početak", "Polazna tačka ture.", Guid.NewGuid(), null, true, new Coordinate(45.2000, 19.8800));
        LateVidikovacTrail.AddKeypoint("Vidikovac", "Večera u restoranu.", Guid.NewGuid(), null, false, new Coordinate(45.1557, 19.8450));
        LateVidikovacTrail.LinkKeypointToVenue(LateVidikovacTrail.Keypoints[1].Id, VenueSeed.Vidikovac.Id, true);
        LateVidikovacTrail.SetTransportTimes([new TransportTime(TransportMode.Walking, [9000])]);
    }

    public static Tour[] All => [VidikovacTrail, LateVidikovacTrail];
}
