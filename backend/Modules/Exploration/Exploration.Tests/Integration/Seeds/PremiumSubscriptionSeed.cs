using Payment.Domain.PremiumSubscriptions;

namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// What Payment holds about the premium of the demo venue owners: Exploration builds it here
/// from Payment's public domain types, like <see cref="PurchaseSeed"/>, and
/// <see cref="BaseIntegrationTest"/> writes it into Payment's database. Only Skadarska kuća is
/// premium; the other demo owners have no subscription.
/// </summary>
internal static class PremiumSubscriptionSeed
{
    public static readonly PremiumSubscription SkadarskaKucaTrial;

    static PremiumSubscriptionSeed()
    {
        SkadarskaKucaTrial = new PremiumSubscription(DemoVenueOwners.SkadarskaKuca);
        SkadarskaKucaTrial.StartTrial(DateTime.UtcNow.AddDays(-10));
    }

    public static PremiumSubscription[] All => [SkadarskaKucaTrial];
}
