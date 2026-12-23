using Games.Domain.ChallengeCompletions;
using Games.Domain.GeoPositions;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

public sealed class SocialChallengeParticipationRules
{
    public void EnsureCanActivate(SocialChallenge challenge, ChallengeCompletion? previousCompletion, DateTime now)
    {
        if (previousCompletion is not null)
        {
            throw new DomainException("You have already solved this social challenge.");
        }

        if (!challenge.IsAvailableAt(now))
        {
            throw new DomainException("The social challenge is not available.");
        }
    }

    public void EnsureWithinReach(SocialChallenge challenge, GeoPosition? position)
    {
        if (position is null)
        {
            throw new DomainException("Set your position before activating this social challenge.");
        }

        if (!challenge.IsWithinReach(position))
        {
            throw new DomainException("You are too far from the social challenge. Get closer to activate it.");
        }
    }

    public void EnsureParticipant(SocialChallengeExecution execution, Guid playerId)
    {
        if (execution.Participants.All(participant => participant.PlayerId != playerId))
        {
            throw new NotFoundException("You have not joined this social challenge execution.");
        }
    }

    public bool ExpireIfWindowClosed(SocialChallengeExecution execution, SocialChallenge? challenge, DateTime now)
    {
        if (execution.Status == SocialChallengeExecutionStatus.Active
            && (challenge is null || !challenge.IsAvailableAt(now) || now >= challenge.WindowEndOn(execution.StartedAt)))
        {
            execution.Expire(now);
            return true;
        }

        return false;
    }

    public SocialChallengeExecution? KeepCurrentExecution(
        SocialChallengeExecution? execution, SocialChallenge challenge, DateTime now)
    {
        if (execution is not null && now >= challenge.WindowEndOn(execution.StartedAt))
        {
            execution.Expire(now);
            return null;
        }

        return execution;
    }

    public IReadOnlyList<ChallengeCompletion> CheckPresence(
        SocialChallengeExecution execution, SocialChallenge challenge, Guid playerId, GeoPosition? position, DateTime now)
    {
        if (position is not null && challenge.IsWithinReach(position))
        {
            execution.ConfirmPresence(playerId, now);
        }
        else
        {
            execution.ClearPresence(playerId);
        }

        return Complete(execution, challenge, now);
    }

    public IReadOnlyList<ChallengeCompletion> Complete(
        SocialChallengeExecution execution, SocialChallenge challenge, DateTime now)
    {
        return execution.TryComplete(challenge.RequiredParticipants, now)
            .Select(playerId => new ChallengeCompletion(playerId, challenge.Id, ChallengeType.Social, now, challenge.ExperiencePoints))
            .ToList();
    }
}
