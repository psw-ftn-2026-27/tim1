using Shared.Domain;

namespace Games.Domain.Quests;

public sealed class QuestStep : Entity
{
    public Guid ChallengeId { get; private set; }
    public int Position { get; private set; }

    private QuestStep() { }

    internal QuestStep(Guid challengeId, int position) : base(Guid.NewGuid())
    {
        ChallengeId = challengeId;
        Position = position;
    }

    internal void MoveTo(int position) => Position = position;
}
