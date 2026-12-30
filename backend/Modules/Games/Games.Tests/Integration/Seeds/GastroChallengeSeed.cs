using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;

namespace Games.Tests.Integration.Seeds;

/// <summary>The challenge that ends last is listed before the one that ends first, so the list has to sort them.</summary>
internal static class GastroChallengeSeed
{
    public static readonly GastroChallenge OngoingEndingLast;
    public static readonly GastroChallenge OngoingEndingFirst;
    public static readonly GastroChallenge Ended;
    public static readonly GastroChallenge OngoingWithEntry;
    public static readonly GastroChallenge OngoingWithTastings;
    public static readonly GastroChallenge EndedWithTastings;

    static GastroChallengeSeed()
    {
        var now = DateTime.UtcNow;

        OngoingEndingLast = new("Najbolji burek u gradu", "Burek", "Novi Sad",
            new ChallengeArea(new Location(45.2551, 19.8451), 3000),
            new ChallengePeriod(now.AddDays(-2), now.AddDays(20)));

        OngoingEndingFirst = new("U potrazi za ćevapima", "Ćevapi", "Beograd",
            new ChallengeArea(new Location(44.8176, 20.4569), 15000),
            new ChallengePeriod(now.AddDays(-5), now.AddDays(5)));

        Ended = new("Fiš paprikaš na Dunavu", "Fiš paprikaš", "Sombor",
            new ChallengeArea(new Location(45.7733, 19.1151), 5000),
            new ChallengePeriod(now.AddDays(-30), now.AddDays(-10)));

        // Hospitality chooses the ID of a demo venue, so the entry here has an invented one.
        var ruma = new Location(45.0081, 19.8222);
        OngoingWithEntry = new("Kolači Rume", "Krempita", "Ruma",
            new ChallengeArea(ruma, 2000),
            new ChallengePeriod(now.AddDays(-3), now.AddDays(10)));
        OngoingWithEntry.Enter(DemoVenueOwners.KafeterijaGradskiTrg, Guid.NewGuid(), ruma,
            new DishOffer("Domaća krempita", "Po receptu iz 1950.", 320), ImageSeed.KafeterijaDishPhoto.Id, now);

        // Both dishes of the next two challenges are tasted in TastingLogSeed.
        OngoingWithTastings = new("Rumske palačinke", "Palačinke", "Ruma",
            new ChallengeArea(ruma, 2500),
            new ChallengePeriod(now.AddDays(-4), now.AddDays(12)));
        OngoingWithTastings.Enter(DemoVenueOwners.KafeterijaGradskiTrg, Guid.NewGuid(), ruma,
            new DishOffer("Palačinke sa džemom", "Sa džemom od kajsija", 280), ImageSeed.KafeterijaDishPhoto.Id, now);
        OngoingWithTastings.Enter(DemoVenueOwners.SkadarskaKuca, Guid.NewGuid(), ruma,
            new DishOffer("Palačinke sa orasima", "Prelivene čokoladom", 350), ImageSeed.SkadarskaKucaDishPhoto.Id, now);

        EndedWithTastings = new("Letnji sladoled", "Sladoled", "Ruma",
            new ChallengeArea(ruma, 2500),
            new ChallengePeriod(now.AddDays(-40), now.AddDays(-20)));
        EndedWithTastings.Enter(DemoVenueOwners.KafeterijaGradskiTrg, Guid.NewGuid(), ruma,
            new DishOffer("Sladoled od vanile", "Tri kugle", 300), ImageSeed.KafeterijaDishPhoto.Id, now.AddDays(-40));
        EndedWithTastings.Enter(DemoVenueOwners.SkadarskaKuca, Guid.NewGuid(), ruma,
            new DishOffer("Sladoled od višnje", "Sa svežim voćem", 330), ImageSeed.SkadarskaKucaDishPhoto.Id, now.AddDays(-40));
    }

    public static GastroChallenge[] All => [OngoingEndingLast, OngoingEndingFirst, Ended, OngoingWithEntry, OngoingWithTastings, EndedWithTastings];
}
