using Games.Domain.ChallengeCompletions;

namespace Games.Application.ChallengeCompletions;

public sealed record PlayerCompletionDto(ChallengeType Type, DateTime CompletedAt, int ExperiencePoints);
