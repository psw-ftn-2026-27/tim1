using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Promotions;

/// <summary>
/// Makes and changes a promotion, but only over a product of its owner and only when no other
/// promotion over that product shares a moment with it. A promotion alone cannot tell, because
/// it never sees the product or the other promotions, so the rules live here and not in the
/// application service. The promotions handed over are the unfinished ones of that product,
/// which is the set the rule compares against; a stopped promotion gives its period back.
/// </summary>
public sealed class PromotionScheduling
{
    public Promotion Schedule(
        Guid ownerId,
        Product product,
        IReadOnlyList<Promotion> promotionsOfProduct,
        int percent,
        PromotionPeriod period)
    {
        if (product.OwnerId != ownerId)
        {
            throw new DomainException("Only the owner of a product can offer a promotion on it.");
        }

        EnsureNothingOverlaps(promotionsOfProduct, period);

        return new Promotion(ownerId, product.Id, percent, period);
    }

    /// <summary>
    /// Changes a promotion that already exists. The promotion is left out of the comparison, so
    /// a period it shares only with itself is allowed.
    /// </summary>
    public void Change(
        Promotion promotion,
        IReadOnlyList<Promotion> promotionsOfProduct,
        int percent,
        PromotionPeriod period)
    {
        EnsureNothingOverlaps(
            [.. promotionsOfProduct.Where(other => other.Id != promotion.Id)],
            period);

        promotion.Change(percent, period);
    }

    private static void EnsureNothingOverlaps(IReadOnlyList<Promotion> promotions, PromotionPeriod period)
    {
        if (promotions.Any(promotion => promotion.Overlaps(period)))
        {
            throw new DomainException("The product already has a promotion in that period.");
        }
    }
}
