using Payment.Domain.Wallets;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class WalletSeed
{
    public static readonly Wallet ExplorersWallet = new(WellKnownUsers.Explorer);
    public static readonly Wallet SecondExplorersWallet;

    /// <summary>
    /// The empty wallet of the owner of <see cref="ProductSeed.DemoExplorersTour"/>, so a sale
    /// of that tour lands on a wallet that already exists.
    /// </summary>
    public static readonly Wallet ProductOwnersWallet = new(DemoUsers.Explorer);

    /// <summary>
    /// The wallet of the owner of <see cref="ShoppingCartSeed.BuyersCart"/>, holding more than
    /// that cart comes to, so the whole cart can be paid for.
    /// </summary>
    public static readonly Wallet BuyersWallet;

    // Wallets of the review list: no history at all (two amounts, to order unknown risk), and
    // two with an approved top-up but no transactions, one of them with a larger pending request.
    public static readonly Wallet UnknownLargeWallet = new(Guid.Parse("30000000-0000-0000-0000-000000000001"));
    public static readonly Wallet UnknownSmallWallet = new(Guid.Parse("30000000-0000-0000-0000-000000000002"));
    public static readonly Wallet MediumRiskWallet = new(Guid.Parse("30000000-0000-0000-0000-000000000003"));
    public static readonly Wallet LowRiskWallet = new(Guid.Parse("30000000-0000-0000-0000-000000000004"));

    // The wallet of the similar-requests top-up: topped up, with an approved and a rejected request.
    public static readonly Wallet SimilarityWallet;

    // Holds only resolved requests that serve as examples, so no pending request is assessed on them.
    public static readonly Wallet ResolvedExamplesWallet = new(Guid.Parse("30000000-0000-0000-0000-000000000005"));

    // Wallets of venue owners: the owners of the active trial and of the paid month, and two owners
    // without a subscription, of whom only one can afford a month of premium.
    public static readonly Wallet TrialOwnersWallet;
    public static readonly Wallet PaidMonthOwnersWallet;
    public static readonly Wallet NewSubscribersWallet;
    public static readonly Wallet WalletBelowMonthlyPrice;

    // Wallets of the owners of the carts that remember a coupon, each covering its cart.
    public static readonly Wallet CouponCartWallet;
    public static readonly Wallet ExpiredCouponCartWallet;
    public static readonly Wallet UsedCouponCartWallet;
    public static readonly Wallet RemovedTourCartWallet;

    /// <summary>
    /// A wallet topped up more than a week ago, whose owner meets every condition for the system
    /// to approve a small top-up by itself.
    /// </summary>
    public static readonly Wallet AutoApprovalWallet;

    static WalletSeed()
    {
        AutoApprovalWallet = new Wallet(Guid.Parse("b0000000-0000-0000-0000-000000000001"));
        AutoApprovalWallet.Deposit(200m, DateTime.UtcNow.AddDays(-8));

        SimilarityWallet = new Wallet(Guid.Parse("30000000-0000-0000-0000-000000000006"));
        SimilarityWallet.Deposit(1000m);

        SecondExplorersWallet = new Wallet(WellKnownUsers.SecondExplorer);
        SecondExplorersWallet.Deposit(5000m);
        SecondExplorersWallet.ReserveForWithdrawal(1000m);

        BuyersWallet = new Wallet(DemoUsers.SecondExplorer);
        BuyersWallet.Deposit(5000m);

        TrialOwnersWallet = new Wallet(PremiumSubscriptionSeed.ActiveTrial.OwnerId);
        TrialOwnersWallet.Deposit(100m);

        PaidMonthOwnersWallet = new Wallet(PremiumSubscriptionSeed.PaidMonth.OwnerId);
        PaidMonthOwnersWallet.Deposit(100m);
        PaidMonthOwnersWallet.PayForSubscription(30m);

        NewSubscribersWallet = new Wallet(Guid.Parse("80000000-0000-0000-0000-000000000005"));
        NewSubscribersWallet.Deposit(100m);

        WalletBelowMonthlyPrice = new Wallet(Guid.Parse("80000000-0000-0000-0000-000000000006"));
        WalletBelowMonthlyPrice.Deposit(20m);

        CouponCartWallet = new Wallet(ShoppingCartSeed.CartWithACoupon.OwnerId);
        CouponCartWallet.Deposit(5000m);

        ExpiredCouponCartWallet = new Wallet(ShoppingCartSeed.CartWithAnExpiredCoupon.OwnerId);
        ExpiredCouponCartWallet.Deposit(5000m);

        UsedCouponCartWallet = new Wallet(ShoppingCartSeed.CartWithAUsedCoupon.OwnerId);
        UsedCouponCartWallet.Deposit(5000m);

        RemovedTourCartWallet = new Wallet(ShoppingCartSeed.CartWithoutTheTourOfItsCoupon.OwnerId);
        RemovedTourCartWallet.Deposit(5000m);
    }

    public static Wallet[] All => [ExplorersWallet, SecondExplorersWallet, ProductOwnersWallet, BuyersWallet,
        UnknownLargeWallet, UnknownSmallWallet, MediumRiskWallet, LowRiskWallet, SimilarityWallet, ResolvedExamplesWallet,
        TrialOwnersWallet, PaidMonthOwnersWallet, NewSubscribersWallet, WalletBelowMonthlyPrice,
        CouponCartWallet, ExpiredCouponCartWallet, UsedCouponCartWallet, RemovedTourCartWallet, AutoApprovalWallet];
}
