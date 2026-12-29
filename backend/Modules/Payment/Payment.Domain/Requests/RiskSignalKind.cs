namespace Payment.Domain.Requests;

/// <summary>The five signals a risk assessment rests on.</summary>
public enum RiskSignalKind
{
    PendingAmount,
    TimeSinceFirstTransaction,
    WithdrawalsAgainstTopUps,
    UnspentTopUps,
    RejectedRequests
}
