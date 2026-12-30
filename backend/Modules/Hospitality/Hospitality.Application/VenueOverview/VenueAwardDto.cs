namespace Hospitality.Application.VenueOverview;

/// <summary>An award of a venue for winning a gastro challenge: its dish, its city and when it ended.</summary>
public sealed record VenueAwardDto(Guid ChallengeId, string Dish, string City, DateTime EndedAt);
