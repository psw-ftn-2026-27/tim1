namespace Social.Domain.Travels;

/// <summary>One challenge the user solved. The time is in UTC.</summary>
public sealed record SolvedChallenge(ChallengeType Type, DateTime SolvedAt, int ExperiencePoints);
