namespace Payment.Application.Promotions;

public sealed record StartPromotionDto(
    Guid ProductId,
    int Percent,
    DateTime StartsAt,
    DateTime EndsAt);
