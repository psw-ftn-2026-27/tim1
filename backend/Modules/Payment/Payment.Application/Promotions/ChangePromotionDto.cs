namespace Payment.Application.Promotions;

/// <summary>The product of a promotion is not part of the change, so it is not asked for.</summary>
public sealed record ChangePromotionDto(
    int Percent,
    DateTime StartsAt,
    DateTime EndsAt);
