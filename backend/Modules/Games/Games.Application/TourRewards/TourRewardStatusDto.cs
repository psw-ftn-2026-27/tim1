namespace Games.Application.TourRewards;

public sealed record TourRewardStatusDto(
    Guid SessionId,
    Guid TourId,
    string TourName,
    DateTime CompletedAt,
    int? ClaimableExperiencePoints,
    TourRewardDto? Reward);
