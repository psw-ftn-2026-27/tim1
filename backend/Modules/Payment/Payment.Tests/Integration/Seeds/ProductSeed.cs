using Payment.Domain.Products;

namespace Payment.Tests.Integration.Seeds;

internal static class ProductSeed
{
    public static readonly Product DemoExplorersTour = new(
        new ProductReference(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000001")),
        "Walk around the Petrovaradin fortress",
        1200m,
        DemoUsers.Explorer);

    public static readonly Product TourOfAForgottenOwner = new(
        new ProductReference(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000002")),
        "Ride across Fruska gora",
        900m,
        Guid.Parse("90000000-0000-0000-0000-000000000001"));

    /// <summary>A tour on a deeper discount than the demo tour, so an order by discount has two.</summary>
    public static readonly Product TourOnADeeperPromotion = new(
        new ProductReference(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000003")),
        "Zip line over the Danube",
        2000m,
        DemoUsers.Explorer);

    /// <summary>A free tour, on which no reward can be offered.</summary>
    public static readonly Product FreeTour = new(
        new ProductReference(ProductType.Tour, Guid.Parse("30000000-0000-0000-0000-000000000004")),
        "Evening stroll along the quay",
        0m,
        DemoUsers.ThirdExplorer);

    public static Product[] All =>
        [DemoExplorersTour, TourOfAForgottenOwner, TourOnADeeperPromotion, FreeTour];
}
