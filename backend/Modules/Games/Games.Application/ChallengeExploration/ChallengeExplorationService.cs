using Exploration.Contracts;
using Games.Application.ExplorableChallenges;
using Games.Application.PlayerExplorations;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;

namespace Games.Application.ChallengeExploration;

public sealed class ChallengeExplorationService
{
    private readonly IPlayerExplorationRepository _explorationRepository;
    private readonly IExplorableChallengeReadRepository _challengeReadRepository;
    private readonly IExplorationApi _explorationApi;
    private readonly IUnitOfWork _unitOfWork;

    public ChallengeExplorationService(
        IPlayerExplorationRepository explorationRepository,
        IExplorableChallengeReadRepository challengeReadRepository,
        IExplorationApi explorationApi,
        IUnitOfWork unitOfWork)
    {
        _explorationRepository = explorationRepository;
        _challengeReadRepository = challengeReadRepository;
        _explorationApi = explorationApi;
        _unitOfWork = unitOfWork;
    }

    // The position is stored by Exploration, in its own transaction, and the discoveries here.
    // If saving the discoveries fails, the position stays saved: the next position catches up,
    // because every published challenge near it is discovered then.
    public async Task SavePositionAsync(Guid playerId, SaveExplorationPositionDto dto)
    {
        var position = new Location(dto.Latitude, dto.Longitude);
        await _explorationApi.SaveCurrentPositionAsync(playerId, dto.Latitude, dto.Longitude);

        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();
        var exploration = await _explorationRepository.GetByPlayerAsync(playerId);
        if (exploration is null)
        {
            exploration = new PlayerExploration(playerId);
            _explorationRepository.Add(exploration);
        }

        exploration.Discover(
            position,
            publishedChallenges.Select(challenge => new ExplorableChallenge(
                challenge.Id,
                challenge.Type,
                new Location(challenge.Location.Latitude, challenge.Location.Longitude))),
            DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
