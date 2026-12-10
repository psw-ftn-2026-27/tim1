using Payment.Domain.Promotions;

namespace Payment.Application.Promotions;

public sealed record PromotionDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    int Percent,
    DateTime StartsAt,
    DateTime EndsAt,
    PromotionStatus Status);
