namespace Exploration.Contracts;

/// <summary>
/// One walk of a user through one tour. The same tour appears once for every walk. CompletedAt
/// is null for a walk that is still active or was abandoned; its reached keypoints are listed
/// all the same. Times are in UTC.
/// </summary>
public sealed record TourVisitDto(Guid TourId, DateTime? CompletedAt, List<KeypointVisitDto> ReachedKeypoints);
