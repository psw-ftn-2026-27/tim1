namespace Payment.Domain.Products;

/// <summary>
/// The prices of every tour in the catalog, as the price review compares against them. The median
/// is the middle price, or the average of the two middle prices when the count is even, so one
/// expensive tour does not move the comparison.
/// </summary>
public sealed class CatalogPrices
{
    public int TourCount { get; }
    public decimal Median { get; }

    public CatalogPrices(IReadOnlyList<decimal> prices)
    {
        TourCount = prices.Count;

        if (prices.Count == 0)
        {
            return;
        }

        var sorted = prices.Order().ToList();
        var middle = sorted.Count / 2;
        Median = sorted.Count % 2 == 1
            ? sorted[middle]
            : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
