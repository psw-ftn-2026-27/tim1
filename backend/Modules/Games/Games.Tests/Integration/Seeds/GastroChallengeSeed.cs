using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;

namespace Games.Tests.Integration.Seeds;

/// <summary>The challenge that ends last is listed before the one that ends first, so the list has to sort them.</summary>
internal static class GastroChallengeSeed
{
    public static readonly GastroChallenge OngoingEndingLast;
    public static readonly GastroChallenge OngoingEndingFirst;
    public static readonly GastroChallenge Ended;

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
    }

    public static GastroChallenge[] All => [OngoingEndingLast, OngoingEndingFirst, Ended];
}
