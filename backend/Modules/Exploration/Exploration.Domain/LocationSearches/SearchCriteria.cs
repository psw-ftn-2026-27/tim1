using Exploration.Domain.Tours;

namespace Exploration.Domain.LocationSearches;

// The other search parameters exactly as the tourist entered them; any of them may be missing.
public sealed record SearchCriteria
{
    public string? Title { get; private init; }
    public List<TourDifficulty> Difficulties { get; private init; }
    public List<TransportMode> Transports { get; private init; }
    public List<string> Tags { get; private init; }
    public decimal? MinPrice { get; private init; }
    public decimal? MaxPrice { get; private init; }
    public double? MinLength { get; private init; }
    public double? MaxLength { get; private init; }

    private SearchCriteria()
    {
        Difficulties = null!;
        Transports = null!;
        Tags = null!;
    }

    public SearchCriteria(
        string? title,
        List<TourDifficulty> difficulties,
        List<TransportMode> transports,
        List<string> tags,
        decimal? minPrice,
        decimal? maxPrice,
        double? minLength,
        double? maxLength)
    {
        Title = title;
        Difficulties = difficulties ?? [];
        Transports = transports ?? [];
        Tags = tags ?? [];
        MinPrice = minPrice;
        MaxPrice = maxPrice;
        MinLength = minLength;
        MaxLength = maxLength;
    }
}
