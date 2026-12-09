namespace Payment.Domain.Products;

/// <summary>
/// Judges the demand for one tour and tells its author what to change. The numbers come from
/// several aggregates and no write needs them guarded, so the rules live here and not on an
/// aggregate. Every threshold is a named constant below; the two periods are public, because
/// the counting that fills a <see cref="TourDemand"/> uses them too.
/// </summary>
public sealed class DemandAdvisor
{
    /// <summary>How long ago a tourist must have first added a tour to count among the settled adders.</summary>
    public const int SettlingDays = 14;

    /// <summary>The length of the recent sales period, and of the earlier one it is compared with.</summary>
    public const int SalesPeriodDays = 30;

    private const int MinimumSettledAdders = 20;
    private const decimal DiscountBelowConversion = 10m;
    private const int MinimumWaitingForDiscount = 10;

    private const int MinimumCatalogTours = 5;
    private const decimal PriceReviewAboveMedianPercent = 25m;
    private const int MinimumEarlierPurchases = 5;
    private const decimal PriceReviewAtMostSalesPercent = 70m;

    private const int BundleAfterDaysInCatalog = 30;

    private const decimal SellingWellConversion = 20m;

    public DemandAssessment Evaluate(TourDemand demand, CatalogPrices catalog, DateTime now)
    {
        if (IsSellingWell(demand))
        {
            return new DemandAssessment(DemandAssessmentKind.SellingWell, [], []);
        }

        var suggestions = new List<Suggestion>();
        if (NeedsDiscount(demand))
        {
            suggestions.Add(DiscountSuggestion(demand));
        }

        if (NeedsPriceReview(demand, catalog))
        {
            suggestions.Add(PriceReviewSuggestion(demand, catalog));
        }

        if (NeedsBundle(demand, now))
        {
            suggestions.Add(BundleSuggestion(demand, now));
        }

        if (suggestions.Count > 0)
        {
            return new DemandAssessment(DemandAssessmentKind.Suggestions, suggestions, []);
        }

        if (LacksDataForConversion(demand) && LacksDataForPriceReview(demand, catalog))
        {
            return new DemandAssessment(DemandAssessmentKind.NotEnoughData, [], MissingMinimums(demand, catalog));
        }

        return new DemandAssessment(DemandAssessmentKind.Neutral, [], []);
    }

    private static bool IsSellingWell(TourDemand demand)
    {
        return !LacksDataForConversion(demand)
            && SettledConversion(demand) >= SellingWellConversion
            && demand.RecentPurchases >= demand.EarlierPurchases;
    }

    private static bool NeedsDiscount(TourDemand demand)
    {
        return !LacksDataForConversion(demand)
            && SettledConversion(demand) < DiscountBelowConversion
            && demand.Waiting >= MinimumWaitingForDiscount;
    }

    private static bool NeedsPriceReview(TourDemand demand, CatalogPrices catalog)
    {
        return !LacksDataForPriceReview(demand, catalog)
            && demand.CurrentPrice >= catalog.Median * (100m + PriceReviewAboveMedianPercent) / 100m
            && demand.RecentPurchases * 100m <= demand.EarlierPurchases * PriceReviewAtMostSalesPercent;
    }

    private static bool NeedsBundle(TourDemand demand, DateTime now)
    {
        return demand.WasNeverAddedOrPurchased() && DaysInCatalog(demand, now) >= BundleAfterDaysInCatalog;
    }

    private static bool LacksDataForConversion(TourDemand demand)
    {
        return demand.SettledAdders < MinimumSettledAdders;
    }

    private static bool LacksDataForPriceReview(TourDemand demand, CatalogPrices catalog)
    {
        return catalog.TourCount < MinimumCatalogTours || demand.EarlierPurchases < MinimumEarlierPurchases;
    }

    /// <summary>The share of the settled adders that bought the tour from the list, in percent.</summary>
    private static decimal SettledConversion(TourDemand demand)
    {
        return demand.SettledAddersPurchasedFromWishlist * 100m / demand.SettledAdders;
    }

    private static int DaysInCatalog(TourDemand demand, DateTime now)
    {
        return (int)(now - demand.ListedAt).TotalDays;
    }

    private static List<MissingMinimum> MissingMinimums(TourDemand demand, CatalogPrices catalog)
    {
        var missing = new List<MissingMinimum>
        {
            new(DemandMinimum.SettledAdders, demand.SettledAdders, MinimumSettledAdders)
        };

        if (catalog.TourCount < MinimumCatalogTours)
        {
            missing.Add(new MissingMinimum(DemandMinimum.CatalogTours, catalog.TourCount, MinimumCatalogTours));
        }

        if (demand.EarlierPurchases < MinimumEarlierPurchases)
        {
            missing.Add(new MissingMinimum(DemandMinimum.EarlierPurchases, demand.EarlierPurchases, MinimumEarlierPurchases));
        }

        return missing;
    }

    private static Suggestion DiscountSuggestion(TourDemand demand)
    {
        return new Suggestion(
            SuggestionKind.Discount,
            "Many tourists have been keeping the tour on their wishlist for a while, but few of them bought it. A discount could turn the waiting into sales.",
            [
                new DemandFigure($"Tourists who added it at least {SettlingDays} days ago", demand.SettledAdders),
                new DemandFigure("Of them, bought it from the wishlist", demand.SettledAddersPurchasedFromWishlist),
                new DemandFigure("Conversion among them (%)", Math.Round(SettledConversion(demand), 1)),
                new DemandFigure("Tourists waiting now", demand.Waiting)
            ]);
    }

    private static Suggestion PriceReviewSuggestion(TourDemand demand, CatalogPrices catalog)
    {
        return new Suggestion(
            SuggestionKind.PriceReview,
            "The tour costs well above the usual price in the catalog and sells less than it did before. Consider whether the price is right.",
            [
                new DemandFigure("Current price", demand.CurrentPrice),
                new DemandFigure("Median price in the catalog", catalog.Median),
                new DemandFigure("Tours in the catalog", catalog.TourCount),
                new DemandFigure($"Purchases in the last {SalesPeriodDays} days", demand.RecentPurchases),
                new DemandFigure($"Purchases in the {SalesPeriodDays} days before", demand.EarlierPurchases)
            ]);
    }

    private static Suggestion BundleSuggestion(TourDemand demand, DateTime now)
    {
        return new Suggestion(
            SuggestionKind.Bundle,
            "Nobody has added the tour to a wishlist or bought it since it entered the catalog. Offering it in a bundle with another tour could bring it to tourists.",
            [
                new DemandFigure("Days in the catalog", DaysInCatalog(demand, now)),
                new DemandFigure("Tourists who ever added it", demand.EverAdded),
                new DemandFigure("Purchases ever", demand.AllPurchases)
            ]);
    }
}
