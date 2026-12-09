using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.QuestLocationChallenges;

public sealed class QuestLocationChallenge : AggregateRoot
{
    public Guid QuestId { get; private set; }
    public Location HiddenLocation { get; private set; } = null!;
    public string Task { get; private set; } = null!;
    public string? TextClue { get; private set; }
    public Guid? PhotoId { get; private set; }

    private QuestLocationChallenge() { }

    public QuestLocationChallenge(Guid questId, Location hiddenLocation, string? task, string? textClue, Guid? photoId)
        : base(Guid.NewGuid())
    {
        QuestId = questId;
        Update(hiddenLocation, task, textClue, photoId);
    }

    public void Update(Location hiddenLocation, string? task, string? textClue, Guid? photoId)
    {
        if (string.IsNullOrWhiteSpace(task))
        {
            throw new DomainException("A location step needs a task.");
        }

        if (photoId == Guid.Empty || (photoId is null && string.IsNullOrWhiteSpace(textClue)))
        {
            throw new DomainException("A location step needs a photo or a text clue.");
        }

        HiddenLocation = hiddenLocation;
        Task = task.Trim();
        TextClue = string.IsNullOrWhiteSpace(textClue) ? null : textClue.Trim();
        PhotoId = photoId;
    }
}
