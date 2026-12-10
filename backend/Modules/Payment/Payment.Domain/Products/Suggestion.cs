namespace Payment.Domain.Products;

/// <summary>
/// What the author could change about a tour, why, and the numbers that say so. Whether a
/// suggestion applies is decided by <see cref="DemandAdvisor"/>; the methods below only write it.
/// </summary>
public sealed record Suggestion(
    SuggestionKind Kind,
    string Reason,
    IReadOnlyList<DemandFigure> Figures)
{
    public static Suggestion Discount(TourDemand demand)
    {
        return new Suggestion(
            SuggestionKind.Discount,
            "Many tourists have been keeping the tour on their wishlist for a while, but few of them bought it. A discount could turn the waiting into sales.",
            [
                new DemandFigure($"Tourists who added it at least {DemandAdvisor.SettlingDays} days ago", demand.SettledAdders),
                new DemandFigure("Of them, bought it from the wishlist", demand.SettledAddersPurchasedFromWishlist),
                new DemandFigure($"Conversion among tourists who added it at least {DemandAdvisor.SettlingDays} days ago (%)", Math.Round(demand.SettledConversion(), 1)),
                new DemandFigure("Tourists waiting now", demand.Waiting)
            ]);
    }

    public static Suggestion PriceReview(TourDemand demand, CatalogPrices catalog)
    {
        return new Suggestion(
            SuggestionKind.PriceReview,
            "The tour costs well above the average price in the catalog and sells less than it did before. Consider whether the price is right.",
            [
                new DemandFigure("Current price", demand.CurrentPrice),
                new DemandFigure("Average price in the catalog", Math.Round(catalog.Average, 2)),
                new DemandFigure("Tours in the catalog", catalog.TourCount),
                new DemandFigure($"Purchases in the last {DemandAdvisor.SalesPeriodDays} days", demand.RecentPurchases),
                new DemandFigure($"Purchases in the {DemandAdvisor.SalesPeriodDays} days before", demand.EarlierPurchases)
            ]);
    }

    public static Suggestion Bundle(TourDemand demand, DateTime now)
    {
        return new Suggestion(
            SuggestionKind.Bundle,
            "Nobody has added the tour to a wishlist or bought it since it entered the catalog. Offering it in a bundle with another tour could bring it to tourists.",
            [
                new DemandFigure("Days in the catalog", demand.DaysInCatalog(now)),
                new DemandFigure("Tourists who ever added it", demand.EverAdded),
                new DemandFigure("Purchases ever", demand.AllPurchases)
            ]);
    }
}
