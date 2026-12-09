using Exploration.Contracts;
using Games.Application.ChallengeCompletions;
using Games.Application.LocationChallengeAttempts;
using Games.Application.LocationChallenges;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.LocationChallenges;
using Notifications.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.LocationChallengeSolving;

public sealed class LocationChallengeSolvingService
{
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly ILocationChallengeAttemptRepository _attemptRepository;
    private readonly IChallengeCompletionRepository _completionRepository;
    private readonly LocationChallengeActivation _activation;
    private readonly LocationDiscovery _discovery;
    private readonly IExplorationApi _explorationApi;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public LocationChallengeSolvingService(
        ILocationChallengeRepository locationChallengeRepository,
        ILocationChallengeAttemptRepository attemptRepository,
        IChallengeCompletionRepository completionRepository,
        LocationChallengeActivation activation,
        LocationDiscovery discovery,
        IExplorationApi explorationApi,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _notificationsApi = notificationsApi;
        _locationChallengeRepository = locationChallengeRepository;
        _attemptRepository = attemptRepository;
        _completionRepository = completionRepository;
        _activation = activation;
        _discovery = discovery;
        _explorationApi = explorationApi;
        _unitOfWork = unitOfWork;
    }

    public Task SavePositionAsync(Guid playerId, SaveLocationChallengePositionDto position)
        => _explorationApi.SaveCurrentPositionAsync(playerId, position.Latitude, position.Longitude);

    public async Task ActivateAsync(Guid challengeId, Guid userId)
    {
        var challenge = await _locationChallengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException($"Location challenge {challengeId} does not exist.");
        }

        var position = await _explorationApi.GetCurrentPositionAsync(userId);
        if (position is null)
        {
            throw new DomainException("Set your position before activating a location challenge.");
        }

        var existingAttempt = await _attemptRepository.GetAsync(challengeId, userId);
        var extraMeters = Random.Shared.NextDouble() * SearchCircle.MaxExtraMeters;
        var attempt = _activation.Activate(
            challenge,
            existingAttempt,
            userId,
            new Location(position.Latitude, position.Longitude),
            extraMeters);

        if (existingAttempt is null)
        {
            _attemptRepository.Add(attempt);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckLocationAsync(Guid challengeId, Guid userId)
    {
        var challenge = await _locationChallengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException($"Location challenge {challengeId} does not exist.");
        }

        var attempt = await _attemptRepository.GetAsync(challengeId, userId);
        if (attempt is null)
        {
            throw new NotFoundException($"You have not activated location challenge {challengeId}.");
        }

        var position = await _explorationApi.GetCurrentPositionAsync(userId);
        if (position is null)
        {
            throw new DomainException("Set your position before checking a location.");
        }

        var completion = _discovery.Check(challenge, attempt, new Location(position.Latitude, position.Longitude));
        if (completion is not null)
        {
            _completionRepository.Add(completion);
        }

        await _unitOfWork.SaveChangesAsync();

        if (completion is not null)
        {
            await NotifyCompletedAsync(userId, challenge.Name, completion.ExperiencePointsAwarded);
        }
    }

    private Task NotifyCompletedAsync(Guid userId, string challengeName, int experiencePoints)
    {
        return _notificationsApi.SendAsync(new NotificationRequest(
            [userId],
            NotificationType.Challenge,
            "Izazov završen",
            $"Pronašao si lokaciju izazova „{challengeName}“ i osvojio {experiencePoints} XP.",
            Link: "/games"));
    }
}
