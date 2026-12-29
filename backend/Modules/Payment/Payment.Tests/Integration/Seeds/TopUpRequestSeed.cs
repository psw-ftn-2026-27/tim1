using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;

namespace Payment.Tests.Integration.Seeds;

internal static class TopUpRequestSeed
{
    public static readonly TopUpRequest ExplorersPendingTopUp = new(WalletSeed.ExplorersWallet.Id, 1500m);
    public static readonly TopUpRequest SecondExplorersPendingTopUp = new(WalletSeed.SecondExplorersWallet.Id, 800m);
    public static readonly TopUpRequest ExplorersRejectedTopUp;

    public static readonly TopUpRequest UnknownLargePendingTopUp = new(WalletSeed.UnknownLargeWallet.Id, 900m);
    public static readonly TopUpRequest UnknownSmallPendingTopUp = new(WalletSeed.UnknownSmallWallet.Id, 200m);
    public static readonly TopUpRequest MediumRiskPendingTopUp = new(WalletSeed.MediumRiskWallet.Id, 400m);
    public static readonly TopUpRequest MediumRiskApprovedTopUp;
    public static readonly TopUpRequest LowRiskPendingTopUp = new(WalletSeed.LowRiskWallet.Id, 100m);
    public static readonly TopUpRequest LowRiskApprovedTopUp;

    static TopUpRequestSeed()
    {
        // Each request gets its own record: EF gives an owned instance to one owner only, so a record
        // shared by three requests would be stored for the last of them and lost for the others.
        static RequestDecision StoredDecision() => RequestDecision.ByAdministrator(
            RiskLevel.Low,
            new RiskAssessment([new RiskSignal(RiskSignalKind.RejectedRequests, 0m, 0m, null)]));

        ExplorersRejectedTopUp = new TopUpRequest(WalletSeed.ExplorersWallet.Id, 300m);
        ExplorersRejectedTopUp.Reject("The payment proof does not match the amount.", StoredDecision());

        MediumRiskApprovedTopUp = new TopUpRequest(WalletSeed.MediumRiskWallet.Id, 100m);
        MediumRiskApprovedTopUp.Approve(StoredDecision());

        LowRiskApprovedTopUp = new TopUpRequest(WalletSeed.LowRiskWallet.Id, 1000m);
        LowRiskApprovedTopUp.Approve(StoredDecision());
    }

    public static TopUpRequest[] All =>
    [
        ExplorersPendingTopUp, SecondExplorersPendingTopUp, ExplorersRejectedTopUp,
        UnknownLargePendingTopUp, UnknownSmallPendingTopUp, MediumRiskPendingTopUp, MediumRiskApprovedTopUp,
        LowRiskPendingTopUp, LowRiskApprovedTopUp
    ];
}
