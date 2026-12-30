using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Domain.Requests;

/// <summary>
/// Assesses the risk of a pending wallet request from the wallet and all requests of that wallet,
/// already loaded by the caller. It changes and saves nothing. The request being assessed and the
/// other pending requests of the wallet are not counted as resolved: they only enter the amount
/// signal. All limits below are starting assumptions and are expected to change.
/// </summary>
public sealed class WalletRequestRiskAssessor
{
    private const decimal AmountRatioWithoutRisk = 1m;
    private const decimal AmountRatioWithFullRisk = 5m;
    private const double DaysWithoutRisk = 30;

    public RiskAssessment Assess(
        TopUpRequest request,
        Wallet wallet,
        IReadOnlyCollection<TopUpRequest> walletTopUps,
        IReadOnlyCollection<WithdrawalRequest> walletWithdrawals)
    {
        // The request may not be saved yet, so it is added when the list lacks it: it must enter
        // the amount signal once, and as a pending request it never counts as resolved.
        var topUps = walletTopUps.Any(other => other.Id == request.Id) ? walletTopUps : [.. walletTopUps, request];

        return Assess(false, wallet, topUps, walletWithdrawals);
    }

    public RiskAssessment Assess(
        WithdrawalRequest request,
        Wallet wallet,
        IReadOnlyCollection<TopUpRequest> walletTopUps,
        IReadOnlyCollection<WithdrawalRequest> walletWithdrawals)
    {
        var withdrawals = walletWithdrawals.Any(other => other.Id == request.Id) ? walletWithdrawals : [.. walletWithdrawals, request];

        return Assess(true, wallet, walletTopUps, withdrawals);
    }

    public RequestHistory SummarizeHistory(
        Wallet wallet,
        IReadOnlyCollection<TopUpRequest> walletTopUps,
        IReadOnlyCollection<WithdrawalRequest> walletWithdrawals)
    {
        var statuses = walletTopUps.Select(request => request.Status)
            .Concat(walletWithdrawals.Select(request => request.Status))
            .ToList();

        return new RequestHistory(
            statuses.Count(status => status == WalletRequestStatus.Approved),
            statuses.Count(status => status == WalletRequestStatus.Rejected),
            statuses.Count(status => status == WalletRequestStatus.Pending),
            wallet.Transactions.Count == 0 ? null : wallet.Transactions.Min(transaction => transaction.OccurredAt),
            SumOf(wallet, TransactionType.TopUp),
            SumOf(wallet, TransactionType.Payout),
            SumOf(wallet, TransactionType.Sale));
    }

    private static RiskAssessment Assess(
        bool forWithdrawal,
        Wallet wallet,
        IReadOnlyCollection<TopUpRequest> walletTopUps,
        IReadOnlyCollection<WithdrawalRequest> walletWithdrawals)
    {
        var topUps = walletTopUps.Select(request => (request.Amount, request.Status)).ToList();
        var withdrawals = walletWithdrawals.Select(request => (request.Amount, request.Status)).ToList();
        var sameKind = forWithdrawal ? withdrawals : topUps;

        var toppedUp = SumOf(wallet, TransactionType.TopUp);
        var earned = SumOf(wallet, TransactionType.Sale);
        var spent = SumOf(wallet, TransactionType.Purchase)
            + SumOf(wallet, TransactionType.GiftCardPurchase)
            + SumOf(wallet, TransactionType.SubscriptionPayment);
        var requestedPayouts = withdrawals
            .Where(request => request.Status != WalletRequestStatus.Rejected)
            .Sum(request => request.Amount);
        var uncoveredPayouts = Math.Max(0, requestedPayouts - earned);

        var resolved = topUps.Concat(withdrawals).Count(request => request.Status != WalletRequestStatus.Pending);
        var rejected = topUps.Concat(withdrawals).Count(request => request.Status == WalletRequestStatus.Rejected);

        return new RiskAssessment(
        [
            PendingAmountSignal(sameKind),
            TimeSignal(wallet),
            WithdrawalsSignal(toppedUp, earned, uncoveredPayouts),
            UnspentSignal(forWithdrawal, toppedUp, spent, uncoveredPayouts),
            RejectedSignal(resolved, rejected)
        ]);
    }

    // The sum of this and the other pending requests of the kind against the average approved one.
    private static RiskSignal PendingAmountSignal(List<(decimal Amount, WalletRequestStatus Status)> sameKind)
    {
        var approved = sameKind.Where(request => request.Status == WalletRequestStatus.Approved).ToList();
        if (approved.Count == 0)
        {
            return Skipped(RiskSignalKind.PendingAmount, SkipReason.NoApprovedRequests);
        }

        var pending = sameKind.Where(request => request.Status == WalletRequestStatus.Pending).Sum(request => request.Amount);
        var ratio = pending / approved.Average(request => request.Amount);

        return Calculated(
            RiskSignalKind.PendingAmount,
            ratio,
            (ratio - AmountRatioWithoutRisk) / (AmountRatioWithFullRisk - AmountRatioWithoutRisk));
    }

    private static RiskSignal TimeSignal(Wallet wallet)
    {
        if (wallet.Transactions.Count == 0)
        {
            return Skipped(RiskSignalKind.TimeSinceFirstTransaction, SkipReason.NoTransactions);
        }

        var firstTransactionAt = wallet.Transactions.Min(transaction => transaction.OccurredAt);
        var days = (decimal)(DateTime.UtcNow - firstTransactionAt).TotalDays;

        return Calculated(RiskSignalKind.TimeSinceFirstTransaction, days, 1 - days / (decimal)DaysWithoutRisk);
    }

    // The part of the payouts that earnings from sales do not cover, against the top-ups.
    private static RiskSignal WithdrawalsSignal(decimal toppedUp, decimal earned, decimal uncoveredPayouts)
    {
        if (toppedUp == 0 && earned == 0)
        {
            return Skipped(RiskSignalKind.WithdrawalsAgainstTopUps, SkipReason.NoTopUpsAndNoEarnings);
        }

        if (uncoveredPayouts == 0)
        {
            return Calculated(RiskSignalKind.WithdrawalsAgainstTopUps, 0, 0);
        }

        // Uncovered payouts with nothing topped up cannot be divided; they are the worst case.
        var ratio = toppedUp == 0 ? 1 : uncoveredPayouts / toppedUp;

        return Calculated(RiskSignalKind.WithdrawalsAgainstTopUps, ratio, ratio);
    }

    // The part of the topped-up money not spent on purchases or subscriptions; only a payout not
    // covered by sales makes it matter, since a top-up is not suspicious just because the money is
    // still there.
    private static RiskSignal UnspentSignal(bool forWithdrawal, decimal toppedUp, decimal spent, decimal uncoveredPayouts)
    {
        if (!forWithdrawal || uncoveredPayouts == 0)
        {
            return Skipped(RiskSignalKind.UnspentTopUps, SkipReason.NotApplicable);
        }

        if (toppedUp == 0)
        {
            return Skipped(RiskSignalKind.UnspentTopUps, SkipReason.NoTopUps);
        }

        var unspent = 1 - spent / toppedUp;

        return Calculated(RiskSignalKind.UnspentTopUps, unspent, unspent);
    }

    private static RiskSignal RejectedSignal(int resolved, int rejected)
    {
        if (resolved == 0)
        {
            return Skipped(RiskSignalKind.RejectedRequests, SkipReason.NoResolvedRequests);
        }

        var share = (decimal)rejected / resolved;

        return Calculated(RiskSignalKind.RejectedRequests, share, share);
    }

    private static RiskSignal Calculated(RiskSignalKind kind, decimal value, decimal contribution)
    {
        return new RiskSignal(kind, value, Math.Clamp(contribution, 0, 1), null);
    }

    private static RiskSignal Skipped(RiskSignalKind kind, SkipReason reason)
    {
        return new RiskSignal(kind, null, null, reason);
    }

    private static decimal SumOf(Wallet wallet, TransactionType type)
    {
        return wallet.Transactions.Where(transaction => transaction.Type == type).Sum(transaction => transaction.Amount);
    }
}
