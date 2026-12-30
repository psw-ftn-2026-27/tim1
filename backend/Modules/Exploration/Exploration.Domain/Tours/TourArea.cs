namespace Exploration.Domain.Tours;

// A circle around every keypoint, shown before purchase instead of the hidden locations.
public sealed record TourArea(Coordinate Center, int RadiusMeters);
