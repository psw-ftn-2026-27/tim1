using Exploration.Contracts;
using Games.Application.ChallengeCompletions;
using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallenges;
using Games.Domain.GeoPositions;
using Games.Domain.SocialChallengeExecutions;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengeParticipation;

public sealed class SocialChallengeParticipationService
{
    private readonly ISocialChallengeRepository _challengeRepository;
    private readonly ISocialChallengeExecutionRepository _executionRepository;
    private readonly IChallengeCompletionRepository _completionRepository;
    private readonly SocialChallengeParticipationRules _rules;
    private readonly IExplorationApi _explorationApi;
    private readonly IUnitOfWork _unitOfWork;

    public SocialChallengeParticipationService(
        ISocialChallengeRepository challengeRepository,
        ISocialChallengeExecutionRepository executionRepository,
        IChallengeCompletionRepository completionRepository,
        SocialChallengeParticipationRules rules,
        IExplorationApi explorationApi,
        IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _executionRepository = executionRepository;
        _completionRepository = completionRepository;
        _rules = rules;
        _explorationApi = explorationApi;
        _unitOfWork = unitOfWork;
    }

    public Task SavePositionAsync(Guid playerId, SaveSocialChallengePositionDto position)
        => _explorationApi.SaveCurrentPositionAsync(playerId, position.Latitude, position.Longitude);

    public Task ActivateAsync(Guid playerId, Guid challengeId)
    {
        return _executionRepository.WithChallengeLockAsync(challengeId, async () =>
        {
            var challenge = await _challengeRepository.GetByIdAsync(challengeId)
                ?? throw new NotFoundException($"Social challenge {challengeId} does not exist.");
            var completion = await _completionRepository.GetByPlayerAndChallengeAsync(playerId, challengeId);
            var activeExecution = await _executionRepository.GetActiveAsync(challengeId);
            var position = await GetPositionAsync(playerId);
            var now = DateTime.UtcNow;
            _rules.EnsureCanActivate(challenge, completion, now);
            _rules.EnsureWithinReach(challenge, position);

            var execution = _rules.KeepCurrentExecution(activeExecution, challenge, now);
            if (execution is null)
            {
                execution = new SocialChallengeExecution(challengeId, now);
                _executionRepository.Add(execution);
            }

            execution.Join(playerId, now);
            execution.ConfirmPresence(playerId, now);
            foreach (var result in _rules.Complete(execution, challenge, now))
            {
                _completionRepository.Add(result);
            }

            await _unitOfWork.SaveChangesAsync();
        });
    }

    public Task CheckPresenceAsync(Guid playerId, Guid challengeId, Guid executionId)
    {
        return _executionRepository.WithChallengeLockAsync(challengeId, async () =>
        {
            var execution = await _executionRepository.GetAsync(challengeId, executionId)
                ?? throw new NotFoundException("This social challenge execution does not exist.");
            _rules.EnsureParticipant(execution, playerId);
            if (execution.Status != SocialChallengeExecutionStatus.Active)
            {
                return;
            }

            var challenge = await _challengeRepository.GetByIdAsync(challengeId);
            if (!_rules.ExpireIfWindowClosed(execution, challenge, DateTime.UtcNow) && challenge is not null)
            {
                var position = await GetPositionAsync(playerId);
                // Location lookup can cross the end of the window; use its completion time to decide.
                var now = DateTime.UtcNow;
                if (!_rules.ExpireIfWindowClosed(execution, challenge, now))
                {
                    foreach (var result in _rules.CheckPresence(execution, challenge, playerId, position, now))
                    {
                        _completionRepository.Add(result);
                    }
                }
            }

            await _unitOfWork.SaveChangesAsync();
        });
    }

    private async Task<GeoPosition?> GetPositionAsync(Guid playerId)
    {
        var position = await _explorationApi.GetCurrentPositionAsync(playerId);
        return position is null ? null : GeoPosition.FromCoordinates(position.Latitude, position.Longitude);
    }
}
