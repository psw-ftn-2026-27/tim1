namespace Payment.Application.ScratchCards;

/// <summary>
/// The largest discount is that of the rewards the user can get today, so it is missing outside a
/// scratch day and when there is nothing to get, and so is the moment a coupon won today would
/// expire. The tours are not sent, so they stay a surprise. A missing coupon means there is no
/// card to show opened.
/// </summary>
public sealed record ScratchCardDto(
    bool IsScratchDay,
    DateOnly NextScratchDate,
    int? MaxPercent,
    bool SamePercent,
    DateTime? CouponExpiresAt,
    ScratchCouponDto? Coupon);
