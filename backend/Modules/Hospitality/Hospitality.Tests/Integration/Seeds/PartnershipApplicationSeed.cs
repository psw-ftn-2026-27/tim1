using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Shared.Tests;

namespace Hospitality.Tests.Integration.Seeds;

/// <summary>
/// DunavRestaurant and MlinCafe wait for a decision. The address of TakenAddress belongs to an
/// administrator the host creates in development. The accounts that accepting creates stay in
/// Identity between tests, so every test that accepts uses an application of its own.
/// </summary>
internal static class PartnershipApplicationSeed
{
    public const string AddressWithAccount = "admin1@explorer.dev";

    public static readonly PartnershipApplication DunavRestaurant = new(
        "Restoran Dunav", VenueType.Restaurant, "Dunavska 5, Novi Sad", new GeoLocation(45.2571, 19.8492),
        "Mira Lukić", "dunav@test.com", "+381 21 111 222", "Imamo baštu na obali.");

    public static readonly PartnershipApplication MlinCafe = new(
        "Kafe Mlin", VenueType.Cafe, "Mlinska 2, Sremski Karlovci", new GeoLocation(45.2027, 19.9337),
        "Petar Ilić", "mlin@test.com", "+381 21 333 444", null);

    public static readonly PartnershipApplication TakenAddress = new(
        "Prenoćište Tvrđava", VenueType.Accommodation, "Beogradska 1, Petrovaradin", new GeoLocation(45.2517, 19.8659),
        "Sava Popov", AddressWithAccount, "+381 21 555 666", null);

    public static readonly PartnershipApplication RejectedBar = Rejected();

    public static readonly PartnershipApplication AcceptedVidikovac = Accepted();

    public static readonly PartnershipApplication AcceptedPodrum = new(
        "Vinski podrum Fruška", VenueType.Other, "Vinogradska 3, Sremski Karlovci", new GeoLocation(45.2001, 19.9350),
        "Nikola Đurić", "podrum@test.com", "+381 21 222 333", null);

    public static object[] All => [DunavRestaurant, MlinCafe, TakenAddress, RejectedBar, AcceptedVidikovac, AcceptedPodrum];

    static PartnershipApplicationSeed()
    {
        AcceptedPodrum.Accept(WellKnownUsers.Administrator, DateTime.UtcNow);
    }

    private static PartnershipApplication Rejected()
    {
        var application = new PartnershipApplication(
            "Bar Ponoć", VenueType.Other, "Laze Telečkog 9, Novi Sad", new GeoLocation(45.2556, 19.8462),
            "Ivan Rakić", "ponoc@test.com", "+381 21 777 888", null);
        application.Reject(WellKnownUsers.Administrator, "Objekat nije na ruti nijedne ture.", DateTime.UtcNow);
        return application;
    }

    private static PartnershipApplication Accepted()
    {
        var application = new PartnershipApplication(
            "Restoran Vidikovac", VenueType.Restaurant, "Iriški venac 1, Irig", new GeoLocation(45.1557, 19.8450),
            "Jovana Savić", "vidikovac@test.com", "+381 22 999 000", null);
        application.Accept(WellKnownUsers.Administrator, DateTime.UtcNow);
        return application;
    }
}
