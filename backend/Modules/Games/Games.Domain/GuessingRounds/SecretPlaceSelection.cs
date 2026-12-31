using Games.Domain.FoodPlaces;
using Shared.Domain.Exceptions;

namespace Games.Domain.GuessingRounds;

/// <summary>
/// Chooses the secret place for one player's new round. Every player gets their own, so telling
/// others the answer is of no use. The rule needs every place and all of the player's earlier
/// rounds together, so it lives here rather than in either aggregate.
/// </summary>
public sealed class SecretPlaceSelection
{
    /// <summary>With fewer places the secret would be too easy to guess and would repeat too soon.</summary>
    public const int MinPlaceCount = 12;

    // The place this player had longest ago wins, a place they never had before all others.
    // Equal places are decided at random, so players who start on the same day get different ones.
    public SecretPlace Choose(
        IReadOnlyList<FoodPlace> places, IReadOnlyList<GuessingRound> earlierRounds, Random random)
    {
        if (places.Count < MinPlaceCount)
        {
            throw new DomainException($"The secret restaurant requires at least {MinPlaceCount} places.");
        }

        var candidates = WithoutKindOfLastSecret(places, earlierRounds)
            .GroupBy(place => LastDateAsSecret(place, earlierRounds))
            .MinBy(group => group.Key)!
            .ToList();
        var chosen = candidates[random.Next(candidates.Count)];

        var timesAsSecret = earlierRounds.Count(round => round.Secret.FoodPlaceId == chosen.Id);
        return new SecretPlace(chosen.Id, timesAsSecret % SecretPlace.FrameCount);
    }

    // When every place is of the same kind, the kind cannot change and all of them stay in play.
    private static IReadOnlyList<FoodPlace> WithoutKindOfLastSecret(
        IReadOnlyList<FoodPlace> places, IReadOnlyList<GuessingRound> earlierRounds)
    {
        var lastRound = earlierRounds.MaxBy(round => round.Date);
        var lastPlace = places.FirstOrDefault(place => place.Id == lastRound?.Secret.FoodPlaceId);
        var otherKinds = places.Where(place => place.Kind != lastPlace?.Kind).ToList();

        return otherKinds.Count > 0 ? otherKinds : places;
    }

    private static DateOnly LastDateAsSecret(FoodPlace place, IReadOnlyList<GuessingRound> earlierRounds)
    {
        return earlierRounds
            .Where(round => round.Secret.FoodPlaceId == place.Id)
            .Select(round => round.Date)
            .DefaultIfEmpty(DateOnly.MinValue)
            .Max();
    }
}
