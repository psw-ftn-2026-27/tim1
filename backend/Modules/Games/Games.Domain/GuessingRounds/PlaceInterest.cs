namespace Games.Domain.GuessingRounds;

/// <summary>
/// What the game brought to one place. AverageGuesses and ArrivalRatePercent are null while
/// nobody has discovered the place. Arrivals are reported by the players, not confirmed.
/// </summary>
public sealed record PlaceInterest(
    Guid FoodPlaceId,
    int SeenCount,
    int DiscoveredCount,
    double? AverageGuesses,
    int DirectionsCount,
    int ArrivalCount,
    double? ArrivalRatePercent);
