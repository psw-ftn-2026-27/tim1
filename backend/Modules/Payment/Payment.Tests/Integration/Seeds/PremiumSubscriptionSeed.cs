using Payment.Domain.PremiumSubscriptions;

namespace Payment.Tests.Integration.Seeds;

internal static class PremiumSubscriptionSeed
{
    /// <summary>A venue owner who never started a trial, so no subscription of theirs is seeded.</summary>
    public static readonly Guid OwnerWithoutSubscription = Guid.Parse("80000000-0000-0000-0000-000000000001");

    public static readonly PremiumSubscription ActiveTrial;
    public static readonly PremiumSubscription ExpiredTrial;

    static PremiumSubscriptionSeed()
    {
        ActiveTrial = new PremiumSubscription(Guid.Parse("80000000-0000-0000-0000-000000000002"));
        ActiveTrial.StartTrial(DateTime.UtcNow.AddDays(-10));

        ExpiredTrial = new PremiumSubscription(Guid.Parse("80000000-0000-0000-0000-000000000003"));
        ExpiredTrial.StartTrial(DateTime.UtcNow.AddMonths(-2));
    }

    public static PremiumSubscription[] All => [ActiveTrial, ExpiredTrial];
}
