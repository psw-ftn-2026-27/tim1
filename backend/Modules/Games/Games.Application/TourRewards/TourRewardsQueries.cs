using Exploration.Contracts;
using Games.Application.PlayerProgresses;
using Games.Domain.PlayerProgresses;
using Shared.Domain.Exceptions;

namespace Games.Application.TourRewards;

public sealed class TourRewardsQueries
{
    private readonly IExplorationApi _explorationApi;
    private readonly IPlayerProgressReadRepository _playerProgress;

    public TourRewardsQueries(IExplorationApi explorationApi, IPlayerProgressReadRepository playerProgress)
    {
        _explorationApi = explorationApi;
        _playerProgress = playerProgress;
    }

    public async Task<TourRewardStatusDto> GetStatusAsync(Guid playerId, Guid sessionId)
    {
        var session = await _explorationApi.GetCompletedTourSessionAsync(playerId, sessionId)
            ?? throw new NotFoundException("Završena sesija ture nije dostupna.");

        var reward = await _playerProgress.GetTourRewardAsync(playerId, session.TourId);
        int? claimableExperiencePoints = reward is null && session.FirstCompletedSessionRequiredKeypointCount is int count
            ? TourReward.ExperiencePointsFor(count)
            : null;

        return new TourRewardStatusDto(
            session.SessionId, session.TourId, session.TourName, session.CompletedAt, claimableExperiencePoints, reward);
    }
}
