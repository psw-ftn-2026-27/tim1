using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

public sealed record RejectRequestDto(string Reason, RiskLevel SeenLevel);
