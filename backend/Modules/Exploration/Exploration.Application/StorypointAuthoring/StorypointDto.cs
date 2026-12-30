using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.StorypointAuthoring;

public sealed record StorypointDto(
    Guid Id,
    Guid KeypointId,
    StorypointKind Kind,
    string Name,
    string Story,
    CoordinateDto Location,
    int RadiusMeters);
