using Games.Domain.FoodPlaces;

namespace Games.Domain.GuessingRounds;

/// <summary>
/// Sums up, for every place, how many players saw it as the secret, discovered it, asked for
/// directions and reported arriving. A place that was not the secret gets zeros.
/// </summary>
public sealed class PlaceInterestCalculator
{
    public IReadOnlyList<PlaceInterest> Calculate(IReadOnlyList<FoodPlace> places, IReadOnlyList<GuessingRound> rounds)
    {
        var roundsByPlace = rounds.ToLookup(round => round.Secret.FoodPlaceId);

        return places.Select(place => Summarize(place.Id, roundsByPlace[place.Id].ToList())).ToList();
    }

    private static PlaceInterest Summarize(Guid foodPlaceId, List<GuessingRound> rounds)
    {
        var solved = rounds.Where(round => round.IsSolved).ToList();
        var arrivalCount = solved.Count(round => round.Arrival is not null);

        return new PlaceInterest(
            foodPlaceId,
            rounds.Count,
            solved.Count,
            solved.Count == 0 ? null : solved.Average(round => round.Guesses.Count),
            solved.Sum(round => round.DirectionsCount),
            arrivalCount,
            solved.Count == 0 ? null : 100.0 * arrivalCount / solved.Count);
    }
}
