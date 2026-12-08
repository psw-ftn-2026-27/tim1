using Games.Application.SocialChallenges;
using Shared.Domain;

namespace Games.Application.SocialChallengeParticipation;

public sealed class SocialChallengeParticipationQueries
{
    private readonly ISocialChallengeReadRepository _challengeRepository;

    public SocialChallengeParticipationQueries(ISocialChallengeReadRepository challengeRepository)
    {
        _challengeRepository = challengeRepository;
    }

    public Task<PageResult<AvailableSocialChallengeDto>> GetAvailableAsync(Guid playerId, int page, int pageSize)
    {
        return _challengeRepository.GetAvailableAsync(playerId, DateTime.UtcNow,
            Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<SocialChallengeParticipationDto> GetParticipationAsync(Guid playerId, Guid challengeId)
    {
        var data = await _challengeRepository.GetParticipationAsync(playerId, challengeId, DateTime.UtcNow);
        var challenge = data.Challenge;
        var attendance = data.IsAvailable && data.Result is null ? data.Attendance : null;
        var showLocation = data.IsAvailable && data.Result is null;

        return new SocialChallengeParticipationDto(
            challengeId, challenge?.Name, challenge?.ActiveFrom, challenge?.ActiveUntil,
            challenge?.RequiredParticipants, challenge?.RadiusMeters, challenge?.ExperiencePoints,
            GetStatus(data), attendance?.ExecutionId, attendance?.ActiveParticipants ?? 0,
            attendance?.IsPresent ?? false, data.Result is null ? null : challenge?.CompletionMessage,
            data.Result?.CompletedAt, data.Result?.ExperiencePointsAwarded,
            showLocation ? challenge?.Latitude : null, showLocation ? challenge?.Longitude : null);
    }

    private static SocialChallengeParticipationStatus GetStatus(SocialChallengeParticipationData data) => data switch
    {
        { Result: not null } => SocialChallengeParticipationStatus.Completed,
        { IsAvailable: false } => SocialChallengeParticipationStatus.Unavailable,
        { Attendance: not null } => SocialChallengeParticipationStatus.Participating,
        _ => SocialChallengeParticipationStatus.Available
    };
}
