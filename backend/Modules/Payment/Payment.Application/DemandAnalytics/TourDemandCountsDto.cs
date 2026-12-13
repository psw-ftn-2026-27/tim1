namespace Payment.Application.DemandAnalytics;

/// <summary>
/// The counted numbers of one tour, as the read side delivers them. The queries class turns them
/// into a TourDemand; the meaning of each count is described there.
/// </summary>
public sealed record TourDemandCountsDto(
    Guid TourId,
    string Name,
    int Waiting,
    int EverAdded,
    int PurchasedFromWishlist,
    int SettledAdders,
    int SettledAddersPurchasedFromWishlist,
    int RecentPurchases,
    int EarlierPurchases,
    int AllPurchases,
    decimal Price,
    DateTime ListedAt);
