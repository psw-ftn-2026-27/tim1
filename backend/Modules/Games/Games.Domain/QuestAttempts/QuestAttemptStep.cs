using Shared.Domain;

namespace Games.Domain.QuestAttempts;

public sealed class QuestAttemptStep : Entity
{
    public int Position { get; private set; }
    public QuestAttemptStepKind Kind { get; private set; }
    public Guid ContentId { get; private set; }
    public DateTime? UnlockedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private QuestAttemptStep() { }

    internal QuestAttemptStep(int position, QuestAttemptStepKind kind, Guid contentId)
        : base(Guid.NewGuid())
    {
        Position = position;
        Kind = kind;
        ContentId = contentId;
    }

    internal void Unlock(DateTime now) => UnlockedAt = now;

    internal void Complete(DateTime now) => CompletedAt = now;
}
