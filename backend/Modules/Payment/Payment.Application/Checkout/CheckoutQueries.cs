using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.Promotions;
using Payment.Application.ShoppingCarts;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;

namespace Payment.Application.Checkout;

public sealed class CheckoutQueries
{
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPromotionRepository _promotionRepository;
    private readonly CheckoutDiscounts _discounts;
    private readonly IGiftCardReadRepository _giftCardReadRepository;
    private readonly CartPricing _cartPricing;

    public CheckoutQueries(
        IShoppingCartRepository cartRepository,
        IProductRepository productRepository,
        IPromotionRepository promotionRepository,
        CheckoutDiscounts discounts,
        IGiftCardReadRepository giftCardReadRepository,
        CartPricing cartPricing)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _promotionRepository = promotionRepository;
        _discounts = discounts;
        _giftCardReadRepository = giftCardReadRepository;
        _cartPricing = cartPricing;
    }

    /// <summary>
    /// What the customer's cart would cost with the coupon and the card, worked out by the same
    /// domain service the checkout uses. Nothing is spent or written; a coupon or card that
    /// cannot be used is an error. A customer without a cart sees an empty one.
    /// </summary>
    public async Task<PriceDto> GetPriceAsync(Guid customerId, string? couponCode, Guid? giftCardId)
    {
        var cart = await _cartRepository.GetByOwnerAsync(customerId) ?? new ShoppingCart(customerId);
        var references = cart.Items.Select(item => item.Reference).ToList();
        var products = await _productRepository.GetByReferencesAsync(references);
        var promotions = await _promotionRepository.GetActiveForProductsAsync(
            [.. products.Select(product => product.Id)]);

        var coupon = await _discounts.FindCouponAsync(couponCode);
        var giftCard = await _discounts.FindGiftCardAsync(giftCardId);

        var price = _cartPricing.Calculate(cart, products, promotions, coupon, giftCard, DateTime.UtcNow);

        var couponProductName = products
            .FirstOrDefault(product => product.Reference == price.CouponReference)?.Name;
        return new PriceDto(
            price.Total, price.CouponDiscount, couponProductName, price.CardDiscount, price.FinalPrice, price.CardLost);
    }

    public Task<List<UsableGiftCardDto>> GetUsableGiftCardsAsync(Guid customerId)
    {
        return _giftCardReadRepository.GetValidReceivedAsync(customerId);
    }
}
