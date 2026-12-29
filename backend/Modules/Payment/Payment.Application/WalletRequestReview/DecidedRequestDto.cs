using Payment.Application.Wallets;
using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

/// <summary>A decided request. Risk and DecidedBy are null for decisions made before records existed.</summary>
public sealed record DecidedRequestDto(
    Guid Id,
    WalletRequestType Type,
    Guid SubmitterId,
    string SubmitterName,
    decimal Amount,
    DateTime CreatedAt,
    WalletRequestStatus Status,
    string? RejectionReason,
    DecisionMaker? DecidedBy,
    DateTime? DecidedAt,
    RiskAssessmentDto? Risk);
