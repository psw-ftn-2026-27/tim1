using Microsoft.EntityFrameworkCore;
using Payment.Application.ProductCatalog;
using Payment.Application.Products;
using Payment.Domain.Products;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductReadRepository : IProductReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ProductReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The promotion that applies now is read as two columns of its own, through a subquery that
    // yields nothing for a product without one. That is what makes the filter and the ordering
    // the database's work. Only the discount is read, never a price computed from it: the
    // promotional price stays a domain derivation.
    public async Task<PageResult<ProductDto>> GetCatalogPageAsync(
        Guid viewerId, bool onlyDiscounted, ProductSortOrder sort, int page, int pageSize)
    {
        var now = DateTime.UtcNow;

        var rows = _dbContext.Products.Select(product => new
        {
            Product = product,
            Percent = _dbContext.Promotions
                .Where(promotion =>
                    promotion.ProductId == product.Id
                    && promotion.CancelledAt == null
                    && promotion.Period.StartsAt <= now
                    && promotion.Period.EndsAt >= now)
                .Select(promotion => (int?)promotion.Percent)
                .FirstOrDefault(),
            PromotionEndsAt = _dbContext.Promotions
                .Where(promotion =>
                    promotion.ProductId == product.Id
                    && promotion.CancelledAt == null
                    && promotion.Period.StartsAt <= now
                    && promotion.Period.EndsAt >= now)
                .Select(promotion => (DateTime?)promotion.Period.EndsAt)
                .FirstOrDefault()
        });

        if (onlyDiscounted)
        {
            rows = rows.Where(row => row.Percent != null);
        }

        var totalCount = await rows.CountAsync();

        // A product without an applicable promotion counts as no discount, so it follows all the
        // discounted ones; Postgres would otherwise put those rows first on a descending order.
        var sorted = sort == ProductSortOrder.DiscountDescending
            ? rows.OrderByDescending(row => row.Percent ?? 0).ThenBy(row => row.Product.Name)
            : rows.OrderBy(row => row.Product.Name);

        var items = await sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new ProductDto(
                row.Product.Id,
                row.Product.Reference.EntityType,
                row.Product.Reference.EntityId,
                row.Product.Name,
                row.Product.Price,
                null,
                row.Percent,
                row.PromotionEndsAt,
                row.Product.OwnerId,
                "",
                _dbContext.Purchases.Any(purchase =>
                    purchase.BuyerId == viewerId
                    && purchase.Reference.EntityType == row.Product.Reference.EntityType
                    && purchase.Reference.EntityId == row.Product.Reference.EntityId),
                _dbContext.ShoppingCarts
                    .Where(cart => cart.OwnerId == viewerId)
                    .SelectMany(cart => cart.Items)
                    .Any(item =>
                        item.Reference.EntityType == row.Product.Reference.EntityType
                        && item.Reference.EntityId == row.Product.Reference.EntityId),
                _dbContext.Wishlists
                    .Where(wishlist => wishlist.OwnerId == viewerId)
                    .SelectMany(wishlist => wishlist.Items)
                    .Any(item =>
                        item.RemovedAt == null
                        && item.Reference.EntityType == row.Product.Reference.EntityType
                        && item.Reference.EntityId == row.Product.Reference.EntityId)))
            .ToListAsync();

        return new PageResult<ProductDto>(items, totalCount);
    }

    // The search answers other modules, which are offered the regular price alone, so the
    // promotion fields stay empty here; the catalogue derives them in the domain.
    public Task<List<ProductDto>> SearchProductsAsync(decimal? minPrice, decimal? maxPrice, ProductType? type)
    {
        return _dbContext.Products
            .Where(product =>
                (minPrice == null || product.Price >= minPrice)
                && (maxPrice == null || product.Price <= maxPrice)
                && (type == null || product.Reference.EntityType == type))
            .OrderBy(product => product.Name)
            .Select(product => new ProductDto(
                product.Id,
                product.Reference.EntityType,
                product.Reference.EntityId,
                product.Name,
                product.Price,
                null,
                null,
                null,
                product.OwnerId,
                "",
                false,
                false,
                false))
            .ToListAsync();
    }

    public Task<List<OwnedProductDto>> GetOwnedProductsAsync(Guid ownerId)
    {
        return _dbContext.Products
            .Where(product => product.OwnerId == ownerId)
            .OrderBy(product => product.Name)
            .Select(product => new OwnedProductDto(product.Id, product.Name))
            .ToListAsync();
    }
}
