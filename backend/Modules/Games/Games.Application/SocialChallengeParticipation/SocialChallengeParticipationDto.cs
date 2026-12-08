namespace Games.Application.SocialChallengeParticipation;

public enum SocialChallengeParticipationStatus
{
    Available,
    Participating,
    Completed,
    Unavailable
}

public sealed record SaveSocialChallengePositionDto(double? Latitude, double? Longitude);

public sealed record SocialChallengeParticipationDto(
    Guid ChallengeId,
    string? Name,
    TimeOnly? ActiveFrom,
    TimeOnly? ActiveUntil,
    int? RequiredParticipants,
    int? RadiusMeters,
    int? ExperiencePoints,
    SocialChallengeParticipationStatus Status,
    Guid? ExecutionId,
    int ActiveParticipants,
    bool IsPresent,
    string? CompletionMessage,
    DateTime? CompletedAt,
    int? ExperiencePointsAwarded,
    double? Latitude,
    double? Longitude);
