using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// What Payment holds about the seeded tours: a purchase has to name an Exploration tour, so
/// Exploration builds it here from Payment's public domain types and
/// <see cref="BaseIntegrationTest"/> writes it into Payment's database.
/// </summary>
internal static class PurchaseSeed
{
    public static readonly Purchase SoldTrailBought = new(
        WellKnownUsers.SecondExplorer,
        new ProductReference(ProductType.Tour, TourSeed.PublishedSoldTrail.Id),
        900m);

    public static readonly Purchase IronGateBoughtByExplorer = new(
        WellKnownUsers.Explorer,
        new ProductReference(ProductType.Tour, TourSeed.PublishedIronGate.Id),
        1200m);

    public static readonly Purchase MonasteriesBoughtWithoutSession = new(
        WellKnownUsers.Explorer,
        new ProductReference(ProductType.Tour, TourSeed.PublishedMonasteries.Id),
        0m);

    public static readonly Purchase ArchivedOrchardsBought = new(
        WellKnownUsers.SecondExplorer,
        new ProductReference(ProductType.Tour, TourSeed.ArchivedOrchards.Id),
        0m);

    public static readonly Purchase VenueTrailBoughtByExplorer = new(
        WellKnownUsers.Explorer,
        new ProductReference(ProductType.Tour, TourSeed.PublishedVenueTrail.Id),
        0m);

    public static readonly Purchase VenueTrailBoughtBySecondExplorer = new(
        WellKnownUsers.SecondExplorer,
        new ProductReference(ProductType.Tour, TourSeed.PublishedVenueTrail.Id),
        0m);

    public static Purchase[] All => [SoldTrailBought, IronGateBoughtByExplorer, VenueTrailBoughtByExplorer, VenueTrailBoughtBySecondExplorer];
}
