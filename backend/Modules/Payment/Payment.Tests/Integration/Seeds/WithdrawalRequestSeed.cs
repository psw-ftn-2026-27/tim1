using Payment.Domain.Requests;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Tests.Integration.Seeds;

internal static class WithdrawalRequestSeed
{
    public static readonly WithdrawalRequest SecondExplorersPendingWithdrawal = new(WalletSeed.SecondExplorersWallet.Id, 1000m);

    // Examples for the pending withdrawal above, whose signals are time about 1, withdrawals 0.2,
    // unspent 1: the approved one holds the same, the rejected one differs in one signal.
    public static readonly WithdrawalRequest SimilarApprovedWithdrawal;
    public static readonly WithdrawalRequest SimilarRejectedWithdrawal;

    // Alike the pending top-up of the similar-requests list, to show a withdrawal is never offered for it.
    public static readonly WithdrawalRequest SimilarForTopUpApprovedWithdrawal;

    static WithdrawalRequestSeed()
    {
        var similarAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0.2m, 0.2m, null),
            new RiskSignal(RiskSignalKind.UnspentTopUps, 1m, 1m, null)
        ]);
        SimilarApprovedWithdrawal = new WithdrawalRequest(WalletSeed.ResolvedExamplesWallet.Id, 700m);
        SimilarApprovedWithdrawal.Approve(RequestDecision.ByAdministrator(similarAssessment.Level, similarAssessment));

        var slightlyDifferentAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0.5m, 0.5m, null),
            new RiskSignal(RiskSignalKind.UnspentTopUps, 1m, 1m, null)
        ]);
        SimilarRejectedWithdrawal = new WithdrawalRequest(WalletSeed.ResolvedExamplesWallet.Id, 600m);
        SimilarRejectedWithdrawal.Reject(
            "The payout exceeds what was earned.",
            RequestDecision.ByAdministrator(slightlyDifferentAssessment.Level, slightlyDifferentAssessment));

        var topUpLikeAssessment = new RiskAssessment(
        [
            new RiskSignal(RiskSignalKind.PendingAmount, 8m, 1m, null),
            new RiskSignal(RiskSignalKind.TimeSinceFirstTransaction, 0m, 1m, null),
            new RiskSignal(RiskSignalKind.WithdrawalsAgainstTopUps, 0m, 0m, null),
            new RiskSignal(RiskSignalKind.RejectedRequests, 0.5m, 0.5m, null)
        ]);
        SimilarForTopUpApprovedWithdrawal = new WithdrawalRequest(WalletSeed.ResolvedExamplesWallet.Id, 500m);
        SimilarForTopUpApprovedWithdrawal.Approve(
            RequestDecision.ByAdministrator(topUpLikeAssessment.Level, topUpLikeAssessment));
    }

    public static WithdrawalRequest[] All =>
    [
        SecondExplorersPendingWithdrawal, SimilarApprovedWithdrawal, SimilarRejectedWithdrawal,
        SimilarForTopUpApprovedWithdrawal
    ];
}
