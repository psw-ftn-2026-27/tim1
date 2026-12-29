using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

/// <summary>A resolved request similar to the one under review. Similarity runs from 0 to 1.</summary>
public sealed record SimilarRequestDto(
    Guid Id,
    decimal Similarity,
    decimal Amount,
    WalletRequestStatus Outcome,
    string Reason,
    DateTime DecidedAt);
