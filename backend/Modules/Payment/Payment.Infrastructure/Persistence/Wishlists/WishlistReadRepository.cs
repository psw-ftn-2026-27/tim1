using Microsoft.EntityFrameworkCore;
using Payment.Application.Products;
using Payment.Application.Wishlists;

namespace Payment.Infrastructure.Persistence.Wishlists;

internal sealed class WishlistReadRepository : IWishlistReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public WishlistReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<WishlistItemDto>> GetOpenItemsAsync(Guid ownerId)
    {
        return _dbContext.Wishlists
            .Where(wishlist => wishlist.OwnerId == ownerId)
            .SelectMany(wishlist => wishlist.Items)
            .Where(item => item.RemovedAt == null)
            .Join(
                _dbContext.Products,
                item => new { item.Reference.EntityType, item.Reference.EntityId },
                product => new { product.Reference.EntityType, product.Reference.EntityId },
                (item, product) => new { item, product })
            .OrderByDescending(pair => pair.item.AddedAt)
            .Select(pair => new WishlistItemDto(
                pair.item.Reference.EntityType,
                pair.item.Reference.EntityId,
                pair.product.Name,
                pair.product.Price,
                pair.item.PriceAtAddition,
                pair.item.AddedAt,
                false))
            .ToListAsync();
    }

    public Task<List<ProductReferenceDto>> GetOpenItemReferencesAsync(Guid ownerId)
    {
        return _dbContext.Wishlists
            .Where(wishlist => wishlist.OwnerId == ownerId)
            .SelectMany(wishlist => wishlist.Items)
            .Where(item => item.RemovedAt == null)
            .Select(item => new ProductReferenceDto(item.Reference.EntityType, item.Reference.EntityId))
            .ToListAsync();
    }
}
