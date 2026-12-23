namespace Payment.Application.DemandAnalytics;

/// <summary>A missing conversion means nobody has added the tour to a wishlist.</summary>
public sealed record TourDemandDto(
    Guid TourId,
    string Name,
    int Waiting,
    int EverAdded,
    int PurchasedFromWishlist,
    decimal? Conversion,
    decimal PotentialRevenue);
