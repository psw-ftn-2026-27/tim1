namespace Games.Application.SocialChallengeParticipation;

public sealed record AvailableSocialChallengeDto(
    Guid ChallengeId,
    string Name,
    TimeOnly ActiveFrom,
    TimeOnly ActiveUntil,
    int RequiredParticipants,
    int ExperiencePoints);
