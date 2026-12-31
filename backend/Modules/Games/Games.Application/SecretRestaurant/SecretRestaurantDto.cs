using Games.Application.LocationChallenges;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;

namespace Games.Application.SecretRestaurant;

/// <summary>
/// Today's game as one player sees it. IsAvailable is false while there are too few places.
/// Round is null until the player starts guessing.
/// </summary>
public sealed record SecretRestaurantDto(
    bool IsAvailable,
    IReadOnlyList<GuessablePlaceDto> Places,
    GuessingRoundDto? Round);

public sealed record GuessablePlaceDto(
    Guid Id,
    string Name,
    LocationDto Location,
    KitchenKind Kind,
    string DishName,
    IReadOnlyList<DishLabel> Labels);

/// <summary>
/// Secret and Statistics are null until the round is finished, and nothing else in the round
/// says which place is the secret. PhotoStep is the last step of the photo the player may see.
/// </summary>
public sealed record GuessingRoundDto(
    Guid Id,
    IReadOnlyList<GuessDto> Guesses,
    int RemainingGuesses,
    int PhotoStep,
    bool IsFinished,
    bool IsSolved,
    int Points,
    SecretPlaceDto? Secret,
    DayStatisticsDto? Statistics);

/// <summary>Ring is null before the third guess.</summary>
public sealed record GuessDto(int Number, Guid FoodPlaceId, bool IsCorrect, int SharedLabelCount, DistanceRing? Ring);

public sealed record SecretPlaceDto(
    Guid Id,
    string Name,
    LocationDto Location,
    KitchenKind Kind,
    string DishName,
    string DishDescription);

/// <summary>AverageGuesses counts only the players who solved the day and is null when there are none.</summary>
public sealed record DayStatisticsDto(int PlayerCount, int SolvedCount, double? AverageGuesses);
