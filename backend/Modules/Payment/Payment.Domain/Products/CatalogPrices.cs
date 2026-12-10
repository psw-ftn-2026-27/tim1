namespace Payment.Domain.Products;

/// <summary>
/// The prices of every tour in the catalog, as the price review compares against them. The
/// average is zero for an empty catalog; the price review never reads it then, because it needs
/// a minimum number of tours.
/// </summary>
public sealed class CatalogPrices
{
    public int TourCount { get; }
    public decimal Average { get; }

    public CatalogPrices(IReadOnlyList<decimal> prices)
    {
        TourCount = prices.Count;

        if (prices.Count == 0)
        {
            return;
        }

        Average = prices.Average();
    }
}
