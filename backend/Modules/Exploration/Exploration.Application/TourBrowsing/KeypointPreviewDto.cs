using Exploration.Application.Tours;

namespace Exploration.Application.TourBrowsing;

public sealed record KeypointPreviewDto(
    Guid Id,
    string Name,
    string Description,
    Guid ImageId,
    CoordinateDto Location,
    int Position,
    string? Secret);
