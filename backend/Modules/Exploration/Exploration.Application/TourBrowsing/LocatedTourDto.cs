using Exploration.Application.Tours;

namespace Exploration.Application.TourBrowsing;

// A published tour with the location of its first keypoint, where the map pins it.
public sealed record LocatedTourDto(TourDto Tour, CoordinateDto FirstKeypointLocation);
