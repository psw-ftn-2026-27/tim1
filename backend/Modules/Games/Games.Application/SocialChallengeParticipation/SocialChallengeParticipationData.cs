using Games.Application.SocialChallengeManagement;

namespace Games.Application.SocialChallengeParticipation;

public sealed record SocialChallengeParticipationData(
    SocialChallengeDto? Challenge,
    bool IsAvailable,
    SocialChallengeAttendance? Attendance,
    SocialChallengeResult? Result);

public sealed record SocialChallengeAttendance(Guid ExecutionId, int ActiveParticipants, bool IsPresent);

public sealed record SocialChallengeResult(DateTime CompletedAt, int ExperiencePointsAwarded);
