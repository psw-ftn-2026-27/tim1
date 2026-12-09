using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Quests;

public sealed class Quest : AggregateRoot
{
    private readonly List<QuestStep> _steps = [];

    public Guid AuthorId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int XpReward { get; private set; }
    public QuestStatus Status { get; private set; }
    public Guid? QuizId { get; private set; }
    public string? ReturnReason { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public IReadOnlyList<QuestStep> Steps => _steps.OrderBy(step => step.Position).ToList().AsReadOnly();

    private Quest() { }

    public Quest(Guid authorId, string? name, string? description, int xpReward) : base(Guid.NewGuid())
    {
        AuthorId = authorId;
        Status = QuestStatus.Draft;
        UpdateDetails(name, description, xpReward);
    }

    public void UpdateDetails(string? name, string? description, int xpReward)
    {
        EnsureEditable();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A quest needs a name and description.");
        }

        if (xpReward < 0)
        {
            throw new DomainException("Quest XP reward cannot be negative.");
        }

        Name = name.Trim();
        Description = description.Trim();
        XpReward = xpReward;
    }

    public void SetStartingQuiz(Guid quizId)
    {
        EnsureEditable();
        if (quizId == Guid.Empty || (QuizId is not null && QuizId != quizId))
        {
            throw new DomainException("A quest can have one dedicated starting quiz.");
        }

        QuizId = quizId;
    }

    public void AddLocationStep(Guid challengeId)
    {
        EnsureEditable();
        if (challengeId == Guid.Empty || _steps.Any(step => step.ChallengeId == challengeId))
        {
            throw new DomainException("A quest cannot contain the same location challenge twice.");
        }

        _steps.Add(new QuestStep(challengeId, _steps.Count));
    }

    public void RemoveLocationStep(Guid challengeId)
    {
        EnsureEditable();
        var step = _steps.SingleOrDefault(candidate => candidate.ChallengeId == challengeId)
            ?? throw new DomainException("This location step does not belong to the quest.");

        _steps.Remove(step);
        foreach (var remaining in _steps.Where(candidate => candidate.Position > step.Position))
        {
            remaining.MoveTo(remaining.Position - 1);
        }
    }

    public void ReorderLocationSteps(IReadOnlyList<Guid> challengeIds)
    {
        EnsureEditable();
        var storedSteps = _steps.ToDictionary(step => step.ChallengeId);
        if (challengeIds.Count != _steps.Count
            || challengeIds.Distinct().Count() != _steps.Count
            || challengeIds.Any(id => !storedSteps.ContainsKey(id)))
        {
            throw new DomainException("The order must include each location step exactly once.");
        }

        _steps.Clear();
        foreach (var challengeId in challengeIds)
        {
            var step = storedSteps[challengeId];
            step.MoveTo(_steps.Count);
            _steps.Add(step);
        }
    }

    public void EnsureEditable()
    {
        if (Status is not (QuestStatus.Draft or QuestStatus.Returned))
        {
            throw new DomainException("Only draft or returned quests can be edited.");
        }
    }

    internal void SubmitForReview()
    {
        EnsureEditable();
        EnsurePositiveReward();
        Status = QuestStatus.SubmittedForReview;
        ReturnReason = null;
    }

    public void Publish()
    {
        if (Status != QuestStatus.SubmittedForReview)
        {
            throw new DomainException("Only a quest submitted for review can be published.");
        }

        EnsurePositiveReward();
        Status = QuestStatus.Published;
        PublishedAt = DateTime.UtcNow;
    }

    private void EnsurePositiveReward()
    {
        if (XpReward <= 0)
        {
            throw new DomainException("Set a positive XP reward before submitting or publishing the quest.");
        }
    }

    public void ReturnForRevision(string? reason)
    {
        if (Status != QuestStatus.SubmittedForReview || string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Only a submitted quest can be returned with a reason.");
        }

        Status = QuestStatus.Returned;
        ReturnReason = reason.Trim();
    }
}
