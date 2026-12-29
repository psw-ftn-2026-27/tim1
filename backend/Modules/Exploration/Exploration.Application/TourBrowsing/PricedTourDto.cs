using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

public sealed record PricedTourDto(
    Guid Id,
    Guid AuthorId,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    TourStatus Status,
    DateTime? PublishedAt,
    List<TransportTimeDto> TransportTimes,
    GroupSizeDto GroupSize,
    double Length,
    decimal Price,
    CoordinateDto FirstKeypointLocation,
    TourSummaryDto? Summary,
    int? VisitWaitMinutes);
