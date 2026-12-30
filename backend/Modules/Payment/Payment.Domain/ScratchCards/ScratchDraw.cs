using Payment.Domain.Coupons;

namespace Payment.Domain.ScratchCards;

/// <summary>What one scratch leaves behind, handed back so the command that saves can store both.</summary>
public sealed record ScratchDraw(ScratchCard Card, Coupon Coupon);
