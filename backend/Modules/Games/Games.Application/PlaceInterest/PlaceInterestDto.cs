using Games.Domain.FoodPlaces;

namespace Games.Application.PlaceInterest;

/// <summary>
/// What the secret restaurant game brought to one place in one month. AverageGuesses and
/// ArrivalRatePercent are null while nobody has discovered the place that month.
/// </summary>
public sealed record PlaceInterestDto(
    Guid FoodPlaceId,
    string Name,
    KitchenKind Kind,
    string DishName,
    int SeenCount,
    int DiscoveredCount,
    double? AverageGuesses,
    int DirectionsCount,
    int ArrivalCount,
    double? ArrivalRatePercent);
