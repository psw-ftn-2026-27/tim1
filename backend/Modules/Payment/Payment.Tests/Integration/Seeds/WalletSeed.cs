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

    static WalletSeed()
    {
        SimilarityWallet = new Wallet(Guid.Parse("30000000-0000-0000-0000-000000000006"));
        SimilarityWallet.Deposit(1000m);

        SecondExplorersWallet = new Wallet(WellKnownUsers.SecondExplorer);
        SecondExplorersWallet.Deposit(5000m);
        SecondExplorersWallet.ReserveForWithdrawal(1000m);

        BuyersWallet = new Wallet(DemoUsers.SecondExplorer);
        BuyersWallet.Deposit(5000m);
    }

    public static Wallet[] All => [ExplorersWallet, SecondExplorersWallet, ProductOwnersWallet, BuyersWallet,
        UnknownLargeWallet, UnknownSmallWallet, MediumRiskWallet, LowRiskWallet, SimilarityWallet, ResolvedExamplesWallet];
}
