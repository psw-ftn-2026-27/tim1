using Games.Domain.ChallengeCompletions;
using Games.Domain.LocationChallenges;

namespace Games.Domain.PlayerExplorations;

/// <summary>
/// A published challenge that stands somewhere on the map: a quiz with a location, a location
/// challenge (at its start) or a social challenge. Players discover these by walking near them,
/// and an exploration area holds those inside its circle.
/// </summary>
public sealed record ExplorableChallenge(Guid Id, ChallengeType Type, Location Location)
{
    public const double ActivationReachMeters = 50;

    /// <summary>The state of a discovered challenge in the list next to the exploration map.</summary>
    public DiscoveredChallengeState StateFor(Location? position, bool isSolved)
    {
        if (isSolved)
        {
            return DiscoveredChallengeState.Solved;
        }

        return position is not null && position.DistanceTo(Location) <= ActivationReachMeters
            ? DiscoveredChallengeState.Available
            : DiscoveredChallengeState.Discovered;
    }
}
