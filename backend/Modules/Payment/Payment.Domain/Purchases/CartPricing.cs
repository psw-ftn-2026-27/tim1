using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Purchases;

/// <summary>
/// Prices a cart with an optional coupon and an optional gift card. Every item costs what its
/// product costs at that moment, promotion counted; the coupon then lowers one item by its
/// percent, so the two discounts multiply instead of adding up, and the card lowers what is
/// left by its whole amount, but not below zero. Neither is spent here, so the cart view and
/// the checkout price a cart the same way.
/// </summary>
public sealed class CartPricing
{
    private readonly PromotionPricing _promotionPricing;

    public CartPricing(PromotionPricing promotionPricing)
    {
        _promotionPricing = promotionPricing;
    }

    /// <summary>What one item costs at that moment; an item no product stands for has no price.</summary>
    public decimal PriceOf(
        OrderItem item,
        IReadOnlyList<Product> products,
        IReadOnlyList<Promotion> promotions,
        DateTime now)
    {
        var product = products.FirstOrDefault(product => product.Reference == item.Reference)
            ?? throw new NotFoundException(
                $"Product {item.Reference.EntityType} {item.Reference.EntityId} is not registered.");

        return _promotionPricing.PriceOf(product, promotions, now);
    }

    public decimal Total(
        ShoppingCart cart,
        IReadOnlyList<Product> products,
        IReadOnlyList<Promotion> promotions,
        DateTime now)
    {
        return cart.Items.Sum(item => PriceOf(item, products, promotions, now));
    }

    public PriceBreakdown Calculate(
        ShoppingCart cart,
        IReadOnlyList<Product> products,
        IReadOnlyList<Promotion> promotions,
        Coupon? coupon,
        GiftCard? giftCard,
        DateTime now)
    {
        var total = Total(cart, products, promotions, now);

        var couponDiscount = 0m;
        ProductReference? couponReference = null;
        if (coupon is not null)
        {
            coupon.EnsureUsableBy(cart.OwnerId, now);

            var discountedItem = FindDiscountedItem(cart, products, promotions, coupon, now);
            couponReference = discountedItem.Reference;
            var itemPrice = PriceOf(discountedItem, products, promotions, now);
            couponDiscount = Math.Round(itemPrice * coupon.Percent / 100m, 2, MidpointRounding.AwayFromZero);
        }

        var afterCoupon = total - couponDiscount;

        var cardDiscount = 0m;
        var cardLost = 0m;
        if (giftCard is not null)
        {
            giftCard.EnsureUsableBy(cart.OwnerId, now);

            cardDiscount = Math.Min(giftCard.Amount, afterCoupon);
            cardLost = giftCard.Amount - cardDiscount;
        }

        return new PriceBreakdown(total, couponDiscount, cardDiscount, afterCoupon - cardDiscount, cardLost, couponReference);
    }

    /// <summary>
    /// The product the coupon is tied to, or the dearest item of the coupon's owner when it is tied
    /// to none, dearest meaning what it costs at that moment; a cart without such an item cannot
    /// use the coupon.
    /// </summary>
    private OrderItem FindDiscountedItem(
        ShoppingCart cart,
        IReadOnlyList<Product> products,
        IReadOnlyList<Promotion> promotions,
        Coupon coupon,
        DateTime now)
    {
        OrderItem? item;
        if (coupon.ProductId is not null)
        {
            var product = products.FirstOrDefault(product => product.Id == coupon.ProductId);
            item = cart.Items.FirstOrDefault(cartItem => cartItem.Reference == product?.Reference);
        }
        else
        {
            var ownerReferences = products
                .Where(product => product.OwnerId == coupon.OwnerId)
                .Select(product => product.Reference)
                .ToList();
            item = cart.Items
                .Where(cartItem => ownerReferences.Contains(cartItem.Reference))
                .OrderByDescending(cartItem => PriceOf(cartItem, products, promotions, now))
                .FirstOrDefault();
        }

        return item ?? throw new DomainException("The coupon does not apply to anything in your cart.");
    }
}
