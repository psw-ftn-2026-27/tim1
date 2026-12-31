namespace Games.Application.GastroChallengeTasting;

/// <summary>
/// The two dishes the explorer has to compare. When there is nothing to compare, Dishes is empty and
/// Obstacle says why; otherwise Obstacle is null.
/// </summary>
public sealed record PendingComparisonDto(IReadOnlyList<ComparedDishDto> Dishes, ComparisonObstacle? Obstacle);

public sealed record ComparedDishDto(Guid EntryId, string DishName, Guid ImageId, string VenueName);
