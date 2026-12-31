namespace Games.Domain.GuessingRounds;

/// <summary>The player's visit to the discovered place. The player reports the position, so it is not proof of a visit.</summary>
public sealed record Arrival(DateTime ArrivedAt, double DistanceMeters);
