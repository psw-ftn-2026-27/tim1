namespace Games.Contracts;

/// <summary>
/// A challenge the user completed: its kind, when it was completed, in UTC, and the experience
/// points the user was awarded for it.
/// </summary>
public sealed record CompletedChallengeDto(ChallengeType Type, DateTime CompletedAt, int ExperiencePoints);
