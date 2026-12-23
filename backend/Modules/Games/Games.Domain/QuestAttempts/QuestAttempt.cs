using Games.Domain.ChallengeCompletions;
using Games.Domain.GeoPositions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.QuestAttempts;

public sealed class QuestAttempt : AggregateRoot
{
    private const double LocationStepReachMeters = 50;

    private readonly List<QuestAttemptStep> _steps = [];
    private readonly List<QuestQuizAnswer> _answers = [];

    public Guid QuestId { get; private set; }
    public Guid PlayerId { get; private set; }
    public QuestAttemptStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? AbandonedAt { get; private set; }
    public Guid? FirstUnsolvedStepId { get; private set; }
    public int? QuizExperiencePoints { get; private set; }
    public int? AwardedExperiencePoints { get; private set; }
    public IReadOnlyList<QuestAttemptStep> Steps => _steps.AsReadOnly();
    public IReadOnlyList<QuestQuizAnswer> Answers => _answers.AsReadOnly();

    public Guid StartingQuizId => _steps.Single(step => step.Kind == QuestAttemptStepKind.Quiz).ContentId;

    private QuestAttempt() { }

    public QuestAttempt(Guid playerId, Quest quest, Quiz? quiz, GeoPosition? position, bool hasActiveAttempt, DateTime now)
        : base(Guid.NewGuid())
    {
        if (quest.Status != QuestStatus.Published || quiz is null || quest.QuizId != quiz.Id || quiz.QuestId != quest.Id
            || quiz.Latitude is null || quiz.Longitude is null)
        {
            throw new DomainException("This quest is not available to play.");
        }

        if (hasActiveAttempt)
        {
            throw new DomainException("You already have an active attempt for this quest.");
        }

        if (position is null)
        {
            throw new DomainException("Set your position before starting the quest.");
        }

        if (!quiz.IsWithinReach(position))
        {
            throw new DomainException("Move within 50 m of the starting location.");
        }

        QuestId = quest.Id;
        PlayerId = playerId;
        Status = QuestAttemptStatus.Active;
        StartedAt = now;

        var startingStep = new QuestAttemptStep(0, QuestAttemptStepKind.Quiz, quiz.Id);
        startingStep.Unlock(now);
        _steps.Add(startingStep);
        foreach (var step in quest.Steps.OrderBy(step => step.Position))
        {
            _steps.Add(new QuestAttemptStep(_steps.Count, QuestAttemptStepKind.Location, step.ChallengeId));
        }
    }

    public void SubmitQuizAnswer(Quiz quiz, Guid questionId, int answerIndex, DateTime now)
    {
        var step = GetCurrentStep();
        if (step.Kind != QuestAttemptStepKind.Quiz || step.ContentId != quiz.Id || quiz.QuestId != QuestId)
        {
            throw new DomainException("The quiz is not the current step.");
        }

        var question = quiz.Questions.SingleOrDefault(question => question.Position == _answers.Count);
        if (question is null || question.Id != questionId)
        {
            throw new DomainException("This is not the current question.");
        }

        if (answerIndex < 0 || answerIndex >= question.Answers.Count)
        {
            throw new DomainException("The answer is not one of the offered answers.");
        }

        _answers.Add(new QuestQuizAnswer(questionId, answerIndex, question.Position,
            question.Answers[answerIndex].IsCorrect, now));

        if (_answers.Count == quiz.Questions.Count)
        {
            QuizExperiencePoints = quiz.ExperiencePointsFor(_answers.Count(answer => answer.IsCorrect));
            CompleteCurrentStep(step, now);
        }
    }

    public QuestAttemptStep? GetLocationStepToConfirm(Guid stepId)
    {
        var requested = _steps.SingleOrDefault(step => step.Id == stepId && step.Kind == QuestAttemptStepKind.Location)
            ?? throw new DomainException("This is not a location step of the attempt.");

        if (requested.CompletedAt is not null)
        {
            return null;
        }

        if (requested.Id != GetCurrentStep().Id)
        {
            throw new DomainException("This is not the current location step.");
        }

        return requested;
    }

    public void ConfirmLocation(Guid stepId, QuestLocationChallenge challenge, GeoPosition? position, DateTime now)
    {
        var step = GetLocationStepToConfirm(stepId);
        if (step is null)
        {
            return;
        }

        if (step.ContentId != challenge.Id || challenge.QuestId != QuestId)
        {
            throw new DomainException("This is not the current location step.");
        }

        if (position is null)
        {
            throw new DomainException("Set your position before checking this location.");
        }

        if (new Location(position.Latitude, position.Longitude).DistanceTo(challenge.HiddenLocation)
            > LocationStepReachMeters)
        {
            throw new DomainException($"Move within {LocationStepReachMeters} m of the hidden location.");
        }

        CompleteCurrentStep(step, now);
    }

    public void Abandon(DateTime now)
    {
        var unresolved = GetCurrentStep();
        FirstUnsolvedStepId = unresolved.Id;
        AbandonedAt = now;
        Status = QuestAttemptStatus.Abandoned;
    }

    public ChallengeCompletion? RecordCompletionReward(Quest quest, bool hasPreviousCompletion)
    {
        if (CompletedAt is not DateTime completedAt || QuestId != quest.Id || AwardedExperiencePoints is not null)
        {
            return null;
        }

        var reward = hasPreviousCompletion ? 0 : quest.XpReward;
        AwardedExperiencePoints = reward;
        return reward > 0 ? new ChallengeCompletion(PlayerId, QuestId, ChallengeType.Quest, completedAt, reward) : null;
    }

    private QuestAttemptStep GetCurrentStep()
    {
        if (Status != QuestAttemptStatus.Active)
        {
            throw new DomainException("This quest attempt is no longer active.");
        }

        return _steps.Single(step => step.UnlockedAt is not null && step.CompletedAt is null);
    }

    private void CompleteCurrentStep(QuestAttemptStep step, DateTime now)
    {
        step.Complete(now);
        if (step.Position + 1 == _steps.Count)
        {
            CompletedAt = now;
            Status = QuestAttemptStatus.Completed;
            return;
        }

        _steps.Single(next => next.Position == step.Position + 1).Unlock(now);
    }
}
