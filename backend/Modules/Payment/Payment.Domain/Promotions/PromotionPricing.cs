using Payment.Domain.Products;

namespace Payment.Domain.Promotions;

/// <summary>
/// What a product costs at a given moment: its own price, lowered by the promotion that applies
/// then, if one does. A product alone cannot tell, because it never sees a promotion, so the
/// derivation lives here, in the one place the catalogue, the cart and the checkout all read it
/// from. The price is never remembered, so it always answers for the moment it is asked about.
/// </summary>
public sealed class PromotionPricing
{
    public decimal PriceOf(Product product, IReadOnlyList<Promotion> promotions, DateTime now)
    {
        var promotion = PromotionFor(product, promotions, now);
        if (promotion is null)
        {
            return product.Price;
        }

        return PriceOf(product.Price, promotion.Percent);
    }

    /// <summary>
    /// What a price becomes once a discount of this many percent is taken off it. The catalogue
    /// reads a page of rows whose discount the database already told it, so it has no aggregate
    /// to hand over, and the arithmetic stays in this one place all the same.
    /// </summary>
    public decimal PriceOf(decimal price, int percent)
    {
        return Math.Round(price * (100 - percent) / 100m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The promotion of the product that applies at that moment, or nothing when none does. The
    /// catalogue and the cart show what it offers beside the price it leads to.
    /// </summary>
    public Promotion? PromotionFor(Product product, IReadOnlyList<Promotion> promotions, DateTime now)
    {
        return promotions.FirstOrDefault(promotion =>
            promotion.ProductId == product.Id && promotion.StatusAt(now) == PromotionStatus.Running);
    }
}
