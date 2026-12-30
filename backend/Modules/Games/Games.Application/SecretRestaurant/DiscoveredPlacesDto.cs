using Games.Application.LocationChallenges;

namespace Games.Application.SecretRestaurant;

/// <summary>Position is the player's last saved position, null when there is none.</summary>
public sealed record DiscoveredPlacesDto(LocationDto? Position, IReadOnlyList<DiscoveredPlaceDto> Places);

/// <summary>ArrivedAt is null until the player collects the stamp, which is possible until VisitUntil.</summary>
public sealed record DiscoveredPlaceDto(
    Guid RoundId,
    string Name,
    LocationDto Location,
    string DishName,
    string DishDescription,
    DateTime DiscoveredAt,
    DateTime VisitUntil,
    DateTime? ArrivedAt);
