using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>
/// Limits in how many ongoing challenges a venue participates at once: one with a free account,
/// any number with a premium one. No single challenge knows about the others, so it receives them.
/// </summary>
public sealed class ChallengeEntryPolicy
{
    public bool AllowsEntry(IReadOnlyList<GastroChallenge> otherEnteredChallenges, bool isPremium, DateTime now)
    {
        return isPremium || !otherEnteredChallenges.Any(challenge => challenge.IsOngoingAt(now));
    }

    public void EnsureAllowsEntry(IReadOnlyList<GastroChallenge> otherEnteredChallenges, bool isPremium, DateTime now)
    {
        if (!AllowsEntry(otherEnteredChallenges, isPremium, now))
        {
            throw new DomainException("Sa besplatnim nalogom objekat može da učestvuje samo u jednom izazovu u toku.");
        }
    }
}
