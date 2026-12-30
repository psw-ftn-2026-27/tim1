using Exploration.Domain.Tours;

namespace Exploration.Application.TourBrowsing;

public sealed record TourSearchDto
{
    public string? Title { get; init; }
    public List<TourDifficulty> Difficulties { get; init; } = [];
    public List<TransportMode> Transports { get; init; } = [];
    public List<string> Tags { get; init; } = [];
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public double? MinLength { get; init; }
    public double? MaxLength { get; init; }
    public double? CenterLatitude { get; init; }
    public double? CenterLongitude { get; init; }
    public double? RadiusKm { get; init; }
    // The visit time: only tours that can be done then without a skipped keypoint are returned.
    public DateOnly? VisitDate { get; init; }
    public TimeOnly? VisitDeparture { get; init; }
    public TransportMode? VisitTransport { get; init; }
    public TourSortOrder Sort { get; init; } = TourSortOrder.Newest;
}
