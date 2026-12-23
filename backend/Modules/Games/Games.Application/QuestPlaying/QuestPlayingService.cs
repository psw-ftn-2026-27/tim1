using Exploration.Contracts;
using Games.Application.ChallengeCompletions;
using Games.Application.QuestAttempts;
using Games.Application.QuestLocationChallenges;
using Games.Application.Quests;
using Games.Application.Quizzes;
using Games.Domain.GeoPositions;
using Games.Domain.QuestAttempts;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestPlaying;

public sealed class QuestPlayingService
{
    private readonly IQuestRepository _quests;
    private readonly IQuestAttemptRepository _attempts;
    private readonly IQuizRepository _quizzes;
    private readonly IQuestLocationChallengeRepository _challenges;
    private readonly IExplorationApi _explorationApi;
    private readonly IChallengeCompletionRepository _completions;
    private readonly IUnitOfWork _unitOfWork;

    public QuestPlayingService(
        IQuestRepository quests, IQuestAttemptRepository attempts, IQuizRepository quizzes,
        IQuestLocationChallengeRepository challenges, IExplorationApi explorationApi,
        IChallengeCompletionRepository completions, IUnitOfWork unitOfWork)
    {
        _quests = quests;
        _attempts = attempts;
        _quizzes = quizzes;
        _challenges = challenges;
        _explorationApi = explorationApi;
        _completions = completions;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> StartAsync(Guid questId, Guid playerId)
    {
        var position = await GetPositionAsync(playerId);
        return await _quests.WithQuestLockAsync(questId, async () =>
        {
            var quest = await _quests.GetByIdAsync(questId)
                ?? throw new NotFoundException($"Quest {questId} does not exist.");
            var quiz = quest.QuizId is Guid quizId ? await _quizzes.GetQuestQuizAsync(quest.Id, quizId) : null;
            var activeAttempt = await _attempts.HasActiveAsync(quest.Id, playerId);

            var attempt = new QuestAttempt(playerId, quest, quiz, position, activeAttempt, DateTime.UtcNow);
            _attempts.Add(attempt);

            await _unitOfWork.SaveChangesAsync();
            return attempt.Id;
        });
    }

    public Task SubmitQuizAnswerAsync(Guid attemptId, Guid playerId, SubmitQuestQuizAnswerDto dto)
    {
        return _attempts.WithAttemptLockAsync(attemptId, async () =>
        {
            var attempt = await GetAttemptAsync(attemptId, playerId);
            var quiz = await _quizzes.GetQuestQuizAsync(attempt.QuestId, attempt.StartingQuizId)
                ?? throw new NotFoundException("The starting quiz does not exist.");
            attempt.SubmitQuizAnswer(quiz, dto.QuestionId, dto.AnswerIndex, DateTime.UtcNow);

            return await _unitOfWork.SaveChangesAsync();
        });
    }

    public Task ConfirmLocationAsync(Guid attemptId, Guid playerId, ConfirmQuestLocationDto dto)
    {
        return _attempts.WithAttemptLockAsync(attemptId, async () =>
        {
            var attempt = await GetAttemptAsync(attemptId, playerId);
            var step = attempt.GetLocationStepToConfirm(dto.StepId);
            if (step is null)
            {
                return 0;
            }

            var challenge = await _challenges.GetAsync(attempt.QuestId, step.ContentId)
                ?? throw new NotFoundException("This location step does not exist.");
            var position = await GetPositionAsync(playerId);
            attempt.ConfirmLocation(dto.StepId, challenge, position, DateTime.UtcNow);
            if (attempt.Status == QuestAttemptStatus.Completed)
            {
                var quest = await _quests.GetByIdAsync(attempt.QuestId)
                    ?? throw new NotFoundException("The quest does not exist.");
                var hasPreviousCompletion = await _attempts.HasCompletedAsync(attempt.QuestId, playerId, attempt.Id);
                var completion = attempt.RecordCompletionReward(quest, hasPreviousCompletion);
                if (completion is not null)
                {
                    _completions.Add(completion);
                }
            }

            return await _unitOfWork.SaveChangesAsync();
        });
    }

    public Task AbandonAsync(Guid attemptId, Guid playerId)
    {
        return _attempts.WithAttemptLockAsync(attemptId, async () =>
        {
            var attempt = await GetAttemptAsync(attemptId, playerId);
            attempt.Abandon(DateTime.UtcNow);

            return await _unitOfWork.SaveChangesAsync();
        });
    }

    private async Task<QuestAttempt> GetAttemptAsync(Guid attemptId, Guid playerId)
    {
        return await _attempts.GetOwnedAsync(attemptId, playerId)
            ?? throw new NotFoundException($"Quest attempt {attemptId} does not exist.");
    }

    private async Task<GeoPosition?> GetPositionAsync(Guid playerId)
    {
        var position = await _explorationApi.GetCurrentPositionAsync(playerId);
        return position is null ? null : GeoPosition.FromCoordinates(position.Latitude, position.Longitude);
    }
}
