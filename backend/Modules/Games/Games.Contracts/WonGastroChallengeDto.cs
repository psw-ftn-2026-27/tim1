namespace Games.Contracts;

/// <summary>
/// A gastro challenge that a venue has won: the dish the venues competed with, the city and when
/// the challenge ended.
/// </summary>
public sealed record WonGastroChallengeDto(Guid ChallengeId, string Dish, string City, DateTime EndedAt);
