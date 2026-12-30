namespace Exploration.Application.TourExecutions;

/// <summary>One session of a tourist. CompletedAt is null when the session is active or abandoned.</summary>
public sealed record TouristExecutionDto(Guid TourId, DateTime? CompletedAt, List<ReachedKeypointDto> ReachedKeypoints);
