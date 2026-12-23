namespace Payment.Domain.Products;

/// <summary>The amounts of data the advisor needs before it can judge a tour.</summary>
public enum DemandMinimum
{
    SettledAdders,
    CatalogTours,
    EarlierPurchases
}
