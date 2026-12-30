using Payment.Application.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.ShoppingCarts;

public sealed class ShoppingCartQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly ProductOffers _productOffers;
    private readonly PromotionPricing _promotionPricing;
    private readonly CartPricing _cartPricing;

    public ShoppingCartQueries(
        IShoppingCartReadRepository cartReadRepository,
        IShoppingCartRepository cartRepository,
        ProductOffers productOffers,
        PromotionPricing promotionPricing,
        CartPricing cartPricing)
    {
        _cartReadRepository = cartReadRepository;
        _cartRepository = cartRepository;
        _productOffers = productOffers;
        _promotionPricing = promotionPricing;
        _cartPricing = cartPricing;
    }

    /// <summary>
    /// Reads the cart through the aggregate, because the cart remembers no price: what every
    /// item costs and what they come to is derived from the product and the promotion of the
    /// moment. A customer without a cart sees an empty one, and nothing is written.
    /// </summary>
    public async Task<CartDto> GetCartAsync(Guid ownerId)
    {
        var cart = await _cartRepository.GetByOwnerAsync(ownerId);
        if (cart is null)
        {
            return new CartDto([], 0, null);
        }

        var now = DateTime.UtcNow;
        var offers = await _productOffers.GetByReferencesAsync(
            [.. cart.Items.Select(item => item.Reference)], now);
        var products = offers.Select(offer => offer.Product).ToList();
        var promotions = offers.Select(offer => offer.Promotion).OfType<Promotion>().ToList();

        var items = cart.Items
            .Select(item => ToDto(item, offers))
            .ToList();

        return new CartDto(items, _cartPricing.Total(cart, products, promotions, now), cart.CouponCode);
    }

    private CartItemDto ToDto(OrderItem item, IReadOnlyList<OfferedProduct> offers)
    {
        var offer = offers.FirstOrDefault(offer => offer.Product.Reference == item.Reference)
            ?? throw new NotFoundException(
                $"Product {item.Reference.EntityType} {item.Reference.EntityId} is not registered.");
        var product = offer.Product;

        return new CartItemDto(
            product.Reference.EntityType,
            product.Reference.EntityId,
            product.Name,
            product.Price,
            offer.Promotion is null ? null : _promotionPricing.PriceOf(product.Price, offer.Promotion.Percent),
            offer.Promotion?.Percent);
    }

    public Task<int> GetCartItemCountAsync(Guid ownerId)
    {
        return _cartReadRepository.GetItemCountAsync(ownerId);
    }
}
