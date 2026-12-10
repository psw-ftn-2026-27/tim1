using Payment.Domain.Products;

namespace Payment.Application.ShoppingCarts;

/// <summary>
/// One item of the cart, priced at the moment the cart is read. Price is always the regular
/// price of the product; PromotionalPrice and PromotionPercent are filled only while a
/// promotion of that product applies, and the item then counts at the promotional price.
/// </summary>
public sealed record CartItemDto(
    ProductType Type,
    Guid EntityId,
    string Name,
    decimal Price,
    decimal? PromotionalPrice,
    int? PromotionPercent);
