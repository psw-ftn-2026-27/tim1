using Payment.Domain.TopUpRequests;
using Payment.Domain.Wallets;

namespace Payment.Domain.Requests;

/// <summary>
/// Decides whether the system may approve a top-up request by itself. It changes and saves
/// nothing. The request is the one being submitted, not yet saved, so it is not among the
/// earlier top-ups. The limits below are starting assumptions and are expected to change.
/// </summary>
public sealed class TopUpAutoApproval
{
    private const decimal LimitInWindow = 100m;
    private const int AdministratorApprovedTopUpsNeeded = 3;
    private static readonly TimeSpan HistoryNeeded = TimeSpan.FromDays(7);
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);

    public bool CanApprove(
        TopUpRequest request,
        RiskAssessment assessment,
        Wallet wallet,
        IReadOnlyCollection<TopUpRequest> earlierTopUps,
        DateTime now)
    {
        if (assessment.Level != RiskLevel.Low)
        {
            return false;
        }

        if (wallet.Transactions.Count == 0 || now - wallet.Transactions.Min(transaction => transaction.OccurredAt) < HistoryNeeded)
        {
            return false;
        }

        if (earlierTopUps.Count(topUp => topUp.IsApprovedByAdministrator) < AdministratorApprovedTopUpsNeeded)
        {
            return false;
        }

        var approvedBySystemInWindow = earlierTopUps
            .Where(topUp => topUp.IsApprovedBySystem && topUp.Decision!.DecidedAt > now - Window)
            .Sum(topUp => topUp.Amount);

        return approvedBySystemInWindow + request.Amount <= LimitInWindow;
    }
}
