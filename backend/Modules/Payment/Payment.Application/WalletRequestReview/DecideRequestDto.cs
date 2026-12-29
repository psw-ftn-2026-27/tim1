using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

/// <summary>The risk level the administrator saw when deciding.</summary>
public sealed record DecideRequestDto(RiskLevel SeenLevel);
