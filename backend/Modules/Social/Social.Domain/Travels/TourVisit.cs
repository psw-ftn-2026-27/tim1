namespace Social.Domain.Travels;

/// <summary>
/// One walk of the user through a tour. CompletedAt, in UTC, is null while the tour is active
/// and when it was abandoned.
/// </summary>
public sealed record TourVisit(Guid TourId, DateTime? CompletedAt, IReadOnlyList<ReachedKeypoint> ReachedKeypoints);
