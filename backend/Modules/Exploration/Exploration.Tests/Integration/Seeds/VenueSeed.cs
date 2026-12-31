using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// What Hospitality holds about the venues of the demo owners: Exploration builds them here from
/// Hospitality's public domain types, like <see cref="PurchaseSeed"/>, and
/// <see cref="BaseIntegrationTest"/> writes them into Hospitality's database in place of the demo
/// venues, so their IDs and capacities are known. The applications they come from are not stored.
/// </summary>
internal static class VenueSeed
{
    public static readonly Venue SkadarskaKucaForFour;
    public static readonly Venue KonakSirmijumForTen;
    public static readonly Venue KafeterijaTrgForFour;

    static VenueSeed()
    {
        var skadarskaKuca = new PartnershipApplication("Skadarska kuća", VenueType.Restaurant, "Skadarska bb, Beograd",
            new GeoLocation(44.8176, 20.4645), "Ana Kostić", "skadarska.kuca@test.com", "+381 11 000 101", null);
        skadarskaKuca.Accept(WellKnownUsers.Administrator, DateTime.UtcNow);
        SkadarskaKucaForFour = new Venue(skadarskaKuca, DemoVenueOwners.SkadarskaKuca);
        SkadarskaKucaForFour.ChangeHourlyCapacity(4);

        var konakSirmijum = new PartnershipApplication("Konak Sirmijum", VenueType.Accommodation, "Stari šor 120, Sremska Mitrovica",
            new GeoLocation(44.9715, 19.6120), "Stefan Ilić", "konak.sirmijum@test.com", "+381 22 000 102", null);
        konakSirmijum.Accept(WellKnownUsers.Administrator, DateTime.UtcNow);
        KonakSirmijumForTen = new Venue(konakSirmijum, DemoVenueOwners.KonakSirmijum);
        KonakSirmijumForTen.ChangeHourlyCapacity(10);

        var kafeterijaTrg = new PartnershipApplication("Kafeterija Gradski trg", VenueType.Cafe, "Gradski trg bb, Ruma",
            new GeoLocation(45.0081, 19.8222), "Jelena Marić", "kafeterija.trg@test.com", "+381 22 000 103", null);
        kafeterijaTrg.Accept(WellKnownUsers.Administrator, DateTime.UtcNow);
        KafeterijaTrgForFour = new Venue(kafeterijaTrg, DemoVenueOwners.KafeterijaTrg);
        KafeterijaTrgForFour.ChangeHourlyCapacity(4);
    }

    public static Venue[] All => [SkadarskaKucaForFour, KonakSirmijumForTen, KafeterijaTrgForFour];
}
