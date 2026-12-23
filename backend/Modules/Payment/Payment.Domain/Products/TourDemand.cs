namespace Payment.Domain.Products;

/// <summary>
/// The numbers of one tour at one moment, counted from the wishlists and the purchases. Each
/// tourist counts once, however many times they added the tour. Settled adders are the tourists
/// who first added the tour at least <see cref="DemandAdvisor.SettlingDays"/> days ago; recent
/// purchases fall into the last <see cref="DemandAdvisor.SalesPeriodDays"/> days, and earlier
/// purchases into the same number of days before them.
/// </summary>
public sealed record TourDemand(
    int Waiting,
    int EverAdded,
    int PurchasedFromWishlist,
    int SettledAdders,
    int SettledAddersPurchasedFromWishlist,
    int RecentPurchases,
    int EarlierPurchases,
    int AllPurchases,
    decimal CurrentPrice,
    DateTime ListedAt)
{
    /// <summary>The share of the tourists who added the tour that bought it from the list, in percent; empty when nobody added it.</summary>
    public decimal? Conversion()
    {
        if (EverAdded == 0)
        {
            return null;
        }

        return PurchasedFromWishlist * 100m / EverAdded;
    }

    /// <summary>
    /// The share of the settled adders that bought the tour from the list, in percent. Unlike
    /// <see cref="Conversion"/>, it leaves out the tourists who added the tour too recently to
    /// have decided; call it only when there are settled adders.
    /// </summary>
    public decimal SettledConversion()
    {
        return SettledAddersPurchasedFromWishlist * 100m / SettledAdders;
    }

    public int DaysInCatalog(DateTime now)
    {
        return (int)(now - ListedAt).TotalDays;
    }

    public decimal PotentialRevenue()
    {
        return Waiting * CurrentPrice;
    }

    public bool WasNeverAddedOrPurchased()
    {
        return EverAdded == 0 && AllPurchases == 0;
    }
}
