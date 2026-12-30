using Games.Domain.FoodPlaces;

namespace Games.Domain.GuessingRounds;

/// <summary>Compares a guessed place with the secret one. When the ring is shown is decided by the round.</summary>
public sealed class DishComparison
{
    public RevealedHint Compare(FoodPlace guessed, FoodPlace secret)
    {
        var sharedLabelCount = guessed.Labels.Intersect(secret.Labels).Count();
        var ring = guessed.Location.DistanceTo(secret.Location) switch
        {
            <= 300 => DistanceRing.Within300Meters,
            <= 1_000 => DistanceRing.Within1Kilometer,
            <= 3_000 => DistanceRing.Within3Kilometers,
            _ => DistanceRing.Farther
        };

        return new RevealedHint(sharedLabelCount, ring);
    }
}
