using Games.Application.SocialChallengeManagement;
using Games.Application.SocialChallengeParticipation;
using Shared.Domain;

namespace Games.Application.SocialChallenges;

public interface ISocialChallengeReadRepository
{
    Task<PageResult<AvailableSocialChallengeDto>> GetAvailableAsync(Guid playerId, DateTime now, int page, int pageSize);
    Task<SocialChallengeParticipationData> GetParticipationAsync(Guid playerId, Guid challengeId, DateTime now);
    Task<SocialChallengeDto?> GetByIdAsync(Guid id);
    Task<PageResult<SocialChallengeDto>> GetAllAsync(int page, int pageSize);
}
