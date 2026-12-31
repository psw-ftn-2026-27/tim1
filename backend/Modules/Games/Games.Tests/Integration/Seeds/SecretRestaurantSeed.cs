using Games.Domain.GuessingRounds;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

/// <summary>Today's rounds, all with the same secret so the expected numbers are easy to follow. Only the tests of this game seed them.</summary>
internal static class SecretRestaurantSeed
{
    public static readonly SecretPlace Secret = new(FoodPlaceSeed.BurekBakery.Id, 0);

    public static readonly GuessingRound ExplorersRoundWithTwoMisses;
    public static readonly GuessingRound SecondExplorersSolvedRound;

    // Players of their own, whose position a test may save: Games' tests cannot reset Exploration.
    public static readonly Guid PlayerReadyToVisit = Guid.NewGuid();
    public static readonly GuessingRound SolvedRoundReadyToVisit;

    public static readonly Guid PlayerWithStamp = Guid.NewGuid();
    public static readonly GuessingRound VisitedRound;

    static SecretRestaurantSeed()
    {
        var now = DateTime.UtcNow;
        var solvedHint = new RevealedHint(3, DistanceRing.Within300Meters);

        ExplorersRoundWithTwoMisses = new(WellKnownUsers.Explorer, Secret, now);
        ExplorersRoundWithTwoMisses.Guess(FoodPlaceSeed.PretzelBakery.Id, new RevealedHint(2, null), now);
        ExplorersRoundWithTwoMisses.Guess(FoodPlaceSeed.CoffeeCafe.Id, new RevealedHint(0, null), now);

        SecondExplorersSolvedRound = new(WellKnownUsers.SecondExplorer, Secret, now);
        SecondExplorersSolvedRound.Guess(Secret.FoodPlaceId, solvedHint, now);

        SolvedRoundReadyToVisit = new(PlayerReadyToVisit, Secret, now);
        SolvedRoundReadyToVisit.Guess(FoodPlaceSeed.CevapiGrill.Id, new RevealedHint(1, null), now);
        SolvedRoundReadyToVisit.Guess(Secret.FoodPlaceId, solvedHint, now);

        VisitedRound = new(PlayerWithStamp, Secret, now);
        VisitedRound.Guess(Secret.FoodPlaceId, solvedHint, now);
        VisitedRound.RequestDirections();
        VisitedRound.Arrive(12, now);
    }

    public static GuessingRound[] Rounds =>
        [ExplorersRoundWithTwoMisses, SecondExplorersSolvedRound, SolvedRoundReadyToVisit, VisitedRound];

    public static object[] All => [.. FoodPlaceSeed.All, .. Rounds];
}
