namespace Games.Domain.GuessingRounds;

/// <summary>How far the secret restaurant is from a guessed place, only roughly.</summary>
public enum DistanceRing
{
    Within300Meters,
    Within1Kilometer,
    Within3Kilometers,
    Farther
}
