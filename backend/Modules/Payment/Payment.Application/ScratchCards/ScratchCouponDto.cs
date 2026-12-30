using Payment.Domain.Coupons;

namespace Payment.Application.ScratchCards;

public sealed record ScratchCouponDto(
    Guid TourId,
    string TourName,
    int Percent,
    string Code,
    DateTime ExpiresAt,
    CouponStatus Status,
    bool TourOwned);
