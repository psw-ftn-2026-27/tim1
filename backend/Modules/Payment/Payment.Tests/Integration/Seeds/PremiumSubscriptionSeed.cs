using Payment.Domain.PremiumSubscriptions;

namespace Payment.Tests.Integration.Seeds;

internal static class PremiumSubscriptionSeed
{
    /// <summary>A venue owner who never started a trial or paid, so neither a subscription nor a wallet of theirs is seeded.</summary>
    public static readonly Guid OwnerWithoutSubscription = Guid.Parse("80000000-0000-0000-0000-000000000001");

    public static readonly PremiumSubscription ActiveTrial;
    public static readonly PremiumSubscription ExpiredTrial;
    public static readonly PremiumSubscription PaidMonth;

    static PremiumSubscriptionSeed()
    {
        ActiveTrial = new PremiumSubscription(Guid.Parse("80000000-0000-0000-0000-000000000002"));
        ActiveTrial.StartTrial(DateTime.UtcNow.AddDays(-10));

        ExpiredTrial = new PremiumSubscription(Guid.Parse("80000000-0000-0000-0000-000000000003"));
        ExpiredTrial.StartTrial(DateTime.UtcNow.AddMonths(-2));

        PaidMonth = new PremiumSubscription(Guid.Parse("80000000-0000-0000-0000-000000000004"));
        PaidMonth.AddPaidMonth(DateTime.UtcNow.AddDays(-10));
    }

    public static PremiumSubscription[] All => [ActiveTrial, ExpiredTrial, PaidMonth];
}
