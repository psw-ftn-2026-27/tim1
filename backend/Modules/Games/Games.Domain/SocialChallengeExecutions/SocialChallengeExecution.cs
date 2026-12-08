using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

public sealed class SocialChallengeExecution : AggregateRoot
{
    private readonly List<SocialChallengeParticipant> _participants = [];

    public Guid ChallengeId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public SocialChallengeExecutionStatus Status { get; private set; }
    public IReadOnlyList<SocialChallengeParticipant> Participants => _participants.AsReadOnly();

    private SocialChallengeExecution() { }

    public SocialChallengeExecution(Guid challengeId, DateTime now) : base(Guid.NewGuid())
    {
        ChallengeId = challengeId;
        StartedAt = now;
        Status = SocialChallengeExecutionStatus.Active;
    }

    public static DateTime PresenceCutoff(DateTime now) => now.AddSeconds(-30);

    public void Join(Guid playerId, DateTime now)
    {
        RequireActive();
        if (_participants.All(participant => participant.PlayerId != playerId))
        {
            _participants.Add(new SocialChallengeParticipant(playerId, now));
        }
    }

    public void ConfirmPresence(Guid playerId, DateTime now)
    {
        RequireActive();
        GetParticipant(playerId).ConfirmPresence(now);
    }

    public void ClearPresence(Guid playerId)
    {
        RequireActive();
        GetParticipant(playerId).ClearPresence();
    }

    public IReadOnlyList<Guid> PresentPlayerIds(DateTime now)
    {
        var cutoff = PresenceCutoff(now);
        return _participants
            .Where(participant => participant.PresenceConfirmedAt > cutoff)
            .Select(participant => participant.PlayerId)
            .ToList();
    }

    public IReadOnlyList<Guid> TryComplete(int requiredParticipants, DateTime now)
    {
        if (Status != SocialChallengeExecutionStatus.Active)
        {
            return [];
        }

        var presentPlayers = PresentPlayerIds(now);
        if (presentPlayers.Count < requiredParticipants)
        {
            return [];
        }

        Status = SocialChallengeExecutionStatus.Completed;
        EndedAt = now;
        return presentPlayers;
    }

    public void Expire(DateTime now)
    {
        RequireActive();
        Status = SocialChallengeExecutionStatus.Expired;
        EndedAt = now;
    }

    private SocialChallengeParticipant GetParticipant(Guid playerId)
    {
        return _participants.SingleOrDefault(participant => participant.PlayerId == playerId)
            ?? throw new DomainException("You have not joined this social challenge execution.");
    }

    private void RequireActive()
    {
        if (Status != SocialChallengeExecutionStatus.Active)
        {
            throw new DomainException("This social challenge execution has ended.");
        }
    }
}
