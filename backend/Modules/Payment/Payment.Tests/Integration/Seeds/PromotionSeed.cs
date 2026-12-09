using Payment.Domain.Promotions;

namespace Payment.Tests.Integration.Seeds;

/// <summary>
/// One promotion in every state, all over the demo explorer's tour, one over the tour of another
/// owner, and one over the zip line tour. Only <see cref="RunningPromotion"/> and
/// <see cref="DeeperRunningPromotion"/> apply now, so those two tours cost less than their regular
/// price and the tour of a forgotten owner costs its own.
/// </summary>
internal static class PromotionSeed
{
    public const int RunningPercent = 20;

    public const int DeeperRunningPercent = 60;

    /// <summary>The promotion of the demo tour that applies right now.</summary>
    public static readonly Promotion RunningPromotion;

    /// <summary>A promotion of the demo tour that has not started yet.</summary>
    public static readonly Promotion ScheduledPromotion;

    /// <summary>A promotion of the demo tour whose period has run out.</summary>
    public static readonly Promotion PastPromotion;

    /// <summary>A promotion of the demo tour its owner stopped before it started.</summary>
    public static readonly Promotion CancelledPromotion;

    /// <summary>
    /// A promotion over the tour of a forgotten owner, which has run out, so that tour costs its
    /// regular price. The demo explorer must never see it.
    /// </summary>
    public static readonly Promotion AnotherOwnersPromotion;

    /// <summary>
    /// The promotion of the zip line tour that applies right now, deeper than the one over the
    /// demo tour, so an order by discount puts this tour first.
    /// </summary>
    public static readonly Promotion DeeperRunningPromotion;

    static PromotionSeed()
    {
        var now = DateTime.UtcNow;

        RunningPromotion = new Promotion(
            DemoUsers.Explorer,
            ProductSeed.DemoExplorersTour.Id,
            RunningPercent,
            new PromotionPeriod(now.AddDays(-1), now.AddDays(1)),
            now.AddDays(-2));

        ScheduledPromotion = new Promotion(
            DemoUsers.Explorer,
            ProductSeed.DemoExplorersTour.Id,
            10,
            new PromotionPeriod(now.AddDays(10), now.AddDays(20)),
            now.AddDays(-2));

        PastPromotion = new Promotion(
            DemoUsers.Explorer,
            ProductSeed.DemoExplorersTour.Id,
            30,
            new PromotionPeriod(now.AddDays(-10), now.AddDays(-5)),
            now.AddDays(-11));

        CancelledPromotion = new Promotion(
            DemoUsers.Explorer,
            ProductSeed.DemoExplorersTour.Id,
            40,
            new PromotionPeriod(now.AddDays(30), now.AddDays(40)),
            now.AddDays(-2));
        CancelledPromotion.Cancel(now);

        AnotherOwnersPromotion = new Promotion(
            ProductSeed.TourOfAForgottenOwner.OwnerId,
            ProductSeed.TourOfAForgottenOwner.Id,
            50,
            new PromotionPeriod(now.AddDays(-10), now.AddDays(-5)),
            now.AddDays(-11));

        DeeperRunningPromotion = new Promotion(
            DemoUsers.Explorer,
            ProductSeed.TourOnADeeperPromotion.Id,
            DeeperRunningPercent,
            new PromotionPeriod(now.AddDays(-1), now.AddDays(1)),
            now.AddDays(-2));
    }

    /// <summary>What the demo tour costs while <see cref="RunningPromotion"/> applies.</summary>
    public static decimal RunningPromotionPrice =>
        ProductSeed.DemoExplorersTour.Price * (100 - RunningPercent) / 100m;

    public static Promotion[] All =>
    [
        RunningPromotion, ScheduledPromotion, PastPromotion, CancelledPromotion,
        AnotherOwnersPromotion, DeeperRunningPromotion
    ];
}
