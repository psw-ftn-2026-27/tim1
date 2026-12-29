using Games.Application.ChallengeCompletions;
using Games.Contracts;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IChallengeCompletionReadRepository _completionReadRepository;

    public GamesApi(IChallengeCompletionReadRepository completionReadRepository)
    {
        _completionReadRepository = completionReadRepository;
    }

    public Task<int> GetTotalExperiencePointsAsync(Guid userId)
    {
        return _completionReadRepository.GetTotalExperiencePointsAsync(userId);
    }
}
