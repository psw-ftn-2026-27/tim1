using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

public sealed record RiskAssessmentDto(
    RiskLevel Level,
    decimal Score,
    string MainReason,
    List<RiskSignalDto> Signals);
