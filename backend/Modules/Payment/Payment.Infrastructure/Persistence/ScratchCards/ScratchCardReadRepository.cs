using Microsoft.EntityFrameworkCore;
using Payment.Application.ScratchCards;
using Payment.Domain.Coupons;
using Payment.Domain.ScratchCards;

namespace Payment.Infrastructure.Persistence.ScratchCards;

internal sealed class ScratchCardReadRepository : IScratchCardReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ScratchCardReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ScratchCouponDto?> GetCouponOfDateAsync(Guid userId, DateOnly scratchDate)
    {
        var cards = _dbContext.ScratchCards.Where(card =>
            card.UserId == userId && card.ScratchDate == scratchDate);

        return CouponsOf(cards, _dbContext.Coupons).FirstOrDefaultAsync();
    }

    public Task<ScratchCouponDto?> GetLatestValidCouponAsync(Guid userId, DateTime now)
    {
        var cards = _dbContext.ScratchCards.Where(card => card.UserId == userId);
        var validCoupons = _dbContext.Coupons.Where(coupon => coupon.UsedAt == null && coupon.ExpiresAt >= now);

        return CouponsOf(cards, validCoupons).FirstOrDefaultAsync();
    }

    // Neither today's card nor an unexpired coupon can have expired, so the status is one of two.
    private IQueryable<ScratchCouponDto?> CouponsOf(IQueryable<ScratchCard> cards, IQueryable<Coupon> coupons)
    {
        return
            from card in cards
            join coupon in coupons on card.CouponId equals coupon.Id
            join product in _dbContext.Products on coupon.ProductId equals (Guid?)product.Id
            orderby card.ScratchDate descending
            select new ScratchCouponDto(
                product.Reference.EntityId,
                product.Name,
                coupon.Percent,
                coupon.Code,
                coupon.ExpiresAt,
                coupon.UsedAt != null ? CouponStatus.Used : CouponStatus.Valid,
                _dbContext.Purchases.Any(purchase =>
                    purchase.BuyerId == card.UserId
                    && purchase.Reference.EntityType == product.Reference.EntityType
                    && purchase.Reference.EntityId == product.Reference.EntityId));
    }
}
