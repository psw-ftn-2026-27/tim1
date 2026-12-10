namespace Payment.Domain.Products;

/// <summary>
/// Judges the demand for one tour and decides what its author should change; how each
/// suggestion is worded and which numbers it shows is on <see cref="Suggestion"/>. The numbers
/// come from several aggregates and no write needs them guarded, so the rules live here and not
/// on an aggregate. Every threshold is a named constant below; the two periods are public,
/// because the counting that fills a <see cref="TourDemand"/> uses them too.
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
    private const decimal PriceReviewAboveAveragePercent = 25m;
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
            suggestions.Add(Suggestion.Discount(demand));
        }

        if (NeedsPriceReview(demand, catalog))
        {
            suggestions.Add(Suggestion.PriceReview(demand, catalog));
        }

        if (NeedsBundle(demand, now))
        {
            suggestions.Add(Suggestion.Bundle(demand, now));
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
            && demand.SettledConversion() >= SellingWellConversion
            && demand.RecentPurchases >= demand.EarlierPurchases;
    }

    private static bool NeedsDiscount(TourDemand demand)
    {
        return !LacksDataForConversion(demand)
            && demand.SettledConversion() < DiscountBelowConversion
            && demand.Waiting >= MinimumWaitingForDiscount;
    }

    private static bool NeedsPriceReview(TourDemand demand, CatalogPrices catalog)
    {
        return !LacksDataForPriceReview(demand, catalog)
            && demand.CurrentPrice >= catalog.Average * (100m + PriceReviewAboveAveragePercent) / 100m
            && demand.RecentPurchases * 100m <= demand.EarlierPurchases * PriceReviewAtMostSalesPercent;
    }

    private static bool NeedsBundle(TourDemand demand, DateTime now)
    {
        return demand.WasNeverAddedOrPurchased() && demand.DaysInCatalog(now) >= BundleAfterDaysInCatalog;
    }

    private static bool LacksDataForConversion(TourDemand demand)
    {
        return demand.SettledAdders < MinimumSettledAdders;
    }

    private static bool LacksDataForPriceReview(TourDemand demand, CatalogPrices catalog)
    {
        return catalog.TourCount < MinimumCatalogTours || demand.EarlierPurchases < MinimumEarlierPurchases;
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
}
