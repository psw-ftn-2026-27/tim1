using Payment.Application.Products;
using Payment.Application.Promotions;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Payment.Domain.Purchases;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Application.ShoppingCarts;

public sealed class ShoppingCartQueries
{
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IShoppingCartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPromotionRepository _promotionRepository;
    private readonly PromotionPricing _promotionPricing;
    private readonly CartPricing _cartPricing;

    public ShoppingCartQueries(
        IShoppingCartReadRepository cartReadRepository,
        IShoppingCartRepository cartRepository,
        IProductRepository productRepository,
        IPromotionRepository promotionRepository,
        PromotionPricing promotionPricing,
        CartPricing cartPricing)
    {
        _cartReadRepository = cartReadRepository;
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _promotionRepository = promotionRepository;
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
            return new CartDto([], 0);
        }

        var products = await _productRepository.GetByReferencesAsync(
            [.. cart.Items.Select(item => item.Reference)]);
        var promotions = await _promotionRepository.GetActiveForProductsAsync(
            [.. products.Select(product => product.Id)]);
        var now = DateTime.UtcNow;

        var items = cart.Items
            .Select(item => ToDto(item, products, promotions, now))
            .ToList();

        return new CartDto(items, _cartPricing.Total(cart, products, promotions, now));
    }

    private CartItemDto ToDto(
        OrderItem item, IReadOnlyList<Product> products, IReadOnlyList<Promotion> promotions, DateTime now)
    {
        var product = products.FirstOrDefault(product => product.Reference == item.Reference)
            ?? throw new NotFoundException(
                $"Product {item.Reference.EntityType} {item.Reference.EntityId} is not registered.");
        var promotion = _promotionPricing.PromotionFor(product, promotions, now);

        return new CartItemDto(
            product.Reference.EntityType,
            product.Reference.EntityId,
            product.Name,
            product.Price,
            promotion is null ? null : _promotionPricing.PriceOf(product, promotions, now),
            promotion?.Percent);
    }

    public Task<int> GetCartItemCountAsync(Guid ownerId)
    {
        return _cartReadRepository.GetItemCountAsync(ownerId);
    }
}
