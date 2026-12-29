using Payment.Application.Wallets;

namespace Payment.Application.WalletRequestReview;

public sealed record PendingRequestDto(
    Guid Id,
    WalletRequestType Type,
    Guid SubmitterId,
    string SubmitterName,
    decimal Amount,
    DateTime CreatedAt,
    RiskAssessmentDto Risk,
    RequestHistoryDto History);
