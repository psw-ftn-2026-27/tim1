namespace Payment.Application.WalletRequestReview;

public sealed record RequestHistoryDto(
    int ApprovedCount,
    int RejectedCount,
    int PendingCount,
    DateTime? FirstTransactionAt,
    decimal TotalToppedUp,
    decimal TotalPaidOut,
    decimal TotalEarned);
