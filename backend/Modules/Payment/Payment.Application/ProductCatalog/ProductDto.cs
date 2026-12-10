using Payment.Domain.Products;

namespace Payment.Application.ProductCatalog;

/// <summary>
/// A product as a customer sees it. Price is always the regular price; the three promotion
/// fields are filled only while a promotion of the product applies, and PromotionalPrice is
/// then what the customer pays.
/// </summary>
public sealed record ProductDto(
    Guid Id,
    ProductType Type,
    Guid EntityId,
    string Name,
    decimal Price,
    decimal? PromotionalPrice,
    int? PromotionPercent,
    DateTime? PromotionEndsAt,
    Guid OwnerId,
    string OwnerName,
    bool Purchased,
    bool InCart,
    bool InWishlist);
