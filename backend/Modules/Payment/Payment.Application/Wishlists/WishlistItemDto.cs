using Payment.Domain.Products;

namespace Payment.Application.Wishlists;

public sealed record WishlistItemDto(
    ProductType Type,
    Guid EntityId,
    string Name,
    decimal CurrentPrice,
    decimal PriceAtAddition,
    DateTime AddedAt,
    bool InCart);
