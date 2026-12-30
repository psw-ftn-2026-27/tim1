using Games.Application.LocationChallenges;
using Games.Domain.FoodPlaces;

namespace Games.Application.FoodPlaceManagement;

public sealed record CreateFoodPlaceDto(
    string Name,
    LocationDto Location,
    KitchenKind Kind,
    string DishName,
    string DishDescription,
    IReadOnlyList<DishLabel> Labels,
    Guid PhotoId);
