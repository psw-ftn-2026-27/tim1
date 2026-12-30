using Exploration.Application.Tours;

namespace Exploration.Application.TourExecuting;

public sealed record DiscoveredStorypointDto(Guid Id, string Name, string Story, CoordinateDto Location);
