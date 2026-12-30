using Exploration.Contracts;
using Games.Application.FrameCollections;
using Games.Application.PlayerProgresses;
using Games.Domain.FrameCollections;
using Games.Domain.PlayerProgresses;
using Shared.Domain.Exceptions;

namespace Games.Application.TourRewards;

public sealed class TourRewardsService
{
    private readonly IExplorationApi _explorationApi;
    private readonly IPlayerProgressRepository _playerProgress;
    private readonly IFrameCollectionRepository _frameCollections;
    private readonly IUnitOfWork _unitOfWork;

    public TourRewardsService(
        IExplorationApi explorationApi,
        IPlayerProgressRepository playerProgress,
        IFrameCollectionRepository frameCollections,
        IUnitOfWork unitOfWork)
    {
        _explorationApi = explorationApi;
        _playerProgress = playerProgress;
        _frameCollections = frameCollections;
        _unitOfWork = unitOfWork;
    }

    public async Task<TourRewardDto> ClaimAsync(Guid playerId, Guid sessionId)
    {
        var session = await _explorationApi.GetCompletedTourSessionAsync(playerId, sessionId)
            ?? throw new NotFoundException("Završena sesija ture nije dostupna.");

        return await _playerProgress.WithPlayerProgressLockAsync(playerId, async () =>
        {
            var progress = await GetOrCreateProgressAsync(playerId);
            var reward = progress.AwardTourReward(
                session.TourId, session.FirstCompletedSessionId, session.FirstCompletedSessionRequiredKeypointCount);

            var collection = await GetOrCreateCollectionAsync(playerId);
            collection.UnlockTourFrame(session.TourId);
            await _unitOfWork.SaveChangesAsync();

            return new TourRewardDto(reward.TourId, reward.FirstCompletedSessionId, reward.ExperiencePointsAwarded);
        });
    }

    private async Task<PlayerProgress> GetOrCreateProgressAsync(Guid playerId)
    {
        var progress = await _playerProgress.GetByPlayerAsync(playerId);
        if (progress is null)
        {
            progress = new PlayerProgress(playerId);
            _playerProgress.Add(progress);
        }

        return progress;
    }

    private async Task<FrameCollection> GetOrCreateCollectionAsync(Guid playerId)
    {
        var collection = await _frameCollections.GetByPlayerAsync(playerId);
        if (collection is null)
        {
            collection = new FrameCollection(playerId);
            _frameCollections.Add(collection);
        }

        return collection;
    }
}
