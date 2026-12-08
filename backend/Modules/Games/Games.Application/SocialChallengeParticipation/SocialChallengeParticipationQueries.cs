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

    public Task<SocialChallengeParticipationDto> GetParticipationAsync(Guid playerId, Guid challengeId)
    {
        return _challengeRepository.GetParticipationAsync(playerId, challengeId, DateTime.UtcNow);
    }
}
