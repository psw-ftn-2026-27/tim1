namespace Payment.Domain.Requests;

/// <summary>A short history of a wallet, shown to the administrator next to the assessment.</summary>
public sealed record RequestHistory(
    int ApprovedCount,
    int RejectedCount,
    int PendingCount,
    DateTime? FirstTransactionAt,
    decimal TotalToppedUp,
    decimal TotalPaidOut,
    decimal TotalEarned);
