namespace Games.Domain.ChallengeCompletions;

/// <summary>How many challenges of one type. A list of them holds every type, also those with none.</summary>
public sealed record ChallengeTypeCount(ChallengeType Type, int Count);
