namespace Games.Application.TourRewards;

public sealed record TourRewardDto(Guid TourId, Guid FirstCompletedSessionId, int ExperiencePointsAwarded);
