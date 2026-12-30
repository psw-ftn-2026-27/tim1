namespace Payment.Application.ScratchCards;

public interface IScratchCardReadRepository
{
    /// <summary>The coupon of the card scratched on that date, whether or not it is already used.</summary>
    Task<ScratchCouponDto?> GetCouponOfDateAsync(Guid userId, DateOnly scratchDate);

    /// <summary>The coupon of the latest card whose coupon is neither used nor expired.</summary>
    Task<ScratchCouponDto?> GetLatestValidCouponAsync(Guid userId, DateTime now);
}
