using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

public sealed record RiskSignalDto(
    RiskSignalKind Kind,
    decimal? Value,
    decimal? Contribution,
    SkipReason? SkippedBecause,
    string Text);
