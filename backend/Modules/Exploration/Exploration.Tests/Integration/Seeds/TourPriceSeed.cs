using Payment.Contracts;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// What Payment offers for the seeded tours. Payment-owned seed is not reachable from here,
/// so <see cref="BaseIntegrationTest"/> registers these through <see cref="IPaymentApi"/>.
/// PublishedUnregistered is deliberately missing: it is published but has no offer.
/// </summary>
internal static class TourPriceSeed
{
    public const decimal Vineyards = 900m;
    public const decimal Monasteries = 900m;
    public const decimal Lakeside = 0m;
    public const decimal IronGate = 1500m;
    public const decimal BelgradeFortress = 1200m;
}
