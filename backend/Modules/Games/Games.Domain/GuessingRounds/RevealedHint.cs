namespace Games.Domain.GuessingRounds;

/// <summary>
/// What a guess tells the player: how many labels the two dishes share, never which ones, and
/// from the third miss on also the distance ring.
/// </summary>
public sealed record RevealedHint(int SharedLabelCount, DistanceRing? Ring);
