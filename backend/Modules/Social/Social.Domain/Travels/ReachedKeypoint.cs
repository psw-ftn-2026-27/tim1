namespace Social.Domain.Travels;

/// <summary>A keypoint the user reached during a visit. The time is in UTC.</summary>
public sealed record ReachedKeypoint(Guid KeypointId, DateTime ReachedAt);
