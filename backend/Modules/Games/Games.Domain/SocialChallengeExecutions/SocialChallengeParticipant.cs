using Shared.Domain;

namespace Games.Domain.SocialChallengeExecutions;

public sealed class SocialChallengeParticipant : Entity
{
    public Guid PlayerId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime? PresenceConfirmedAt { get; private set; }

    private SocialChallengeParticipant() { }

    internal SocialChallengeParticipant(Guid playerId, DateTime joinedAt) : base(Guid.NewGuid())
    {
        PlayerId = playerId;
        JoinedAt = joinedAt;
    }

    internal void ConfirmPresence(DateTime now)
    {
        PresenceConfirmedAt = now;
    }

    internal void ClearPresence()
    {
        PresenceConfirmedAt = null;
    }
}
