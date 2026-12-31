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

    // The pending top-up of the similar-requests list. Its assessment is worked out from the wallet:
    // amount 1, time about 1, withdrawals 0, rejected 0.5, which is high risk.
    public static readonly TopUpRequest SimilarityPendingTopUp = new(WalletSeed.SimilarityWallet.Id, 800m);
    public static readonly TopUpRequest SimilarityApprovedTopUp;
    public static readonly TopUpRequest SimilarityRejectedTopUp;
    public static readonly TopUpRequest DissimilarApprovedTopUp;
    public static readonly TopUpRequest SimilarForWithdrawalApprovedTopUp;

    /// <summary>The three top-ups an administrator approved for <see cref="WalletSeed.AutoApprovalWallet"/>.</summary>
    public static readonly TopUpRequest[] AutoApprovalHistory;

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

        // The examples hold the signals of the pending top-up, so the approved one is as alike as can
        // be, the rejected one differs in one signal, and the dissimilar one in all.
        var similarAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, 8m, 1m, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0m, 0m, null),
            new RiskSignal(RiskSignalKind.RejectedRequests, 0.5m, 0.5m, null)
        ]);
        SimilarityApprovedTopUp = new TopUpRequest(WalletSeed.SimilarityWallet.Id, 100m);
        SimilarityApprovedTopUp.Approve(RequestDecision.ByAdministrator(similarAssessment.Level, similarAssessment));

        var slightlyDifferentAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, 8m, 1m, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0m, 0m, null),
            new RiskSignal(RiskSignalKind.RejectedRequests, 0.1m, 0.1m, null)
        ]);
        SimilarityRejectedTopUp = new TopUpRequest(WalletSeed.SimilarityWallet.Id, 100m);
        SimilarityRejectedTopUp.Reject(
            "The payment proof is missing.",
            RequestDecision.ByAdministrator(slightlyDifferentAssessment.Level, slightlyDifferentAssessment));

        var dissimilarAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, 0m, 0m, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 30m, 0m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 1m, 1m, null),
            new RiskSignal(RiskSignalKind.RejectedRequests, 1m, 1m, null)
        ]);
        DissimilarApprovedTopUp = new TopUpRequest(WalletSeed.ResolvedExamplesWallet.Id, 100m);
        DissimilarApprovedTopUp.Approve(RequestDecision.ByAdministrator(dissimilarAssessment.Level, dissimilarAssessment));

        // Alike the pending withdrawal of the similar-requests list, to show a top-up is never offered for it.
        var withdrawalLikeAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0.2m, 0.2m, null),
            new RiskSignal(RiskSignalKind.UnspentTopUps, 1m, 1m, null)
        ]);
        SimilarForWithdrawalApprovedTopUp = new TopUpRequest(WalletSeed.ResolvedExamplesWallet.Id, 100m);
        SimilarForWithdrawalApprovedTopUp.Approve(
            RequestDecision.ByAdministrator(withdrawalLikeAssessment.Level, withdrawalLikeAssessment));

        AutoApprovalHistory =
        [
            new TopUpRequest(WalletSeed.AutoApprovalWallet.Id, 100m),
            new TopUpRequest(WalletSeed.AutoApprovalWallet.Id, 100m),
            new TopUpRequest(WalletSeed.AutoApprovalWallet.Id, 100m)
        ];
        foreach (var topUp in AutoApprovalHistory)
        {
            topUp.Approve(StoredDecision());
        }
    }

    public static TopUpRequest[] All =>
    [
        ExplorersPendingTopUp, SecondExplorersPendingTopUp, ExplorersRejectedTopUp,
        UnknownLargePendingTopUp, UnknownSmallPendingTopUp, MediumRiskPendingTopUp, MediumRiskApprovedTopUp,
        LowRiskPendingTopUp, LowRiskApprovedTopUp,
        SimilarityPendingTopUp, SimilarityApprovedTopUp, SimilarityRejectedTopUp, DissimilarApprovedTopUp,
        SimilarForWithdrawalApprovedTopUp,
        .. AutoApprovalHistory
    ];
}
