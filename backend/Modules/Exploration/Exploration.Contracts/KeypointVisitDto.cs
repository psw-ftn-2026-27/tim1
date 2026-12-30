namespace Exploration.Contracts;

/// <summary>A keypoint the user reached during a walk, and when, in UTC.</summary>
public sealed record KeypointVisitDto(Guid KeypointId, DateTime ReachedAt);
