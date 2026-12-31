using Games.Domain.ChallengeCompletions;
using Games.Domain.FoodPlaces;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.GuessingRounds;

/// <summary>
/// Confirms that a player reached the place they discovered and hands back the completion that
/// awards the experience points. The rule needs the place's location and the player's round,
/// so it lives here rather than in either aggregate.
/// </summary>
public sealed class PlaceArrival
{
    public const int ExperiencePoints = 50;

    public ChallengeCompletion Confirm(GuessingRound round, FoodPlace place, Location position, DateTime now)
    {
        if (round.Secret.FoodPlaceId != place.Id)
        {
            throw new DomainException("A round can be completed only at its own secret place.");
        }

        round.Arrive(position.DistanceTo(place.Location), now);

        return new ChallengeCompletion(
            round.PlayerId, round.Id, ChallengeType.SecretRestaurant, now, ExperiencePoints);
    }
}
