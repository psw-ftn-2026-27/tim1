using Microsoft.EntityFrameworkCore;
using Payment.Application.DemandAnalytics;
using Payment.Application.ProductCatalog;
using Payment.Application.Products;
using Payment.Domain.Products;
using Payment.Domain.Wishlists;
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

    public Task<List<OwnedProductDto>> GetOwnedPricedToursAsync(Guid ownerId)
    {
        return _dbContext.Products
            .Where(product =>
                product.OwnerId == ownerId
                && product.Reference.EntityType == ProductType.Tour
                && product.Price > 0)
            .OrderBy(product => product.Name)
            .Select(product => new OwnedProductDto(product.Id, product.Name))
            .ToListAsync();
    }

    public Task<List<TourDemandCountsDto>> GetTourDemandsOfOwnerAsync(Guid ownerId, DateTime now)
    {
        var tours = _dbContext.Products
            .Where(product => product.OwnerId == ownerId && product.Reference.EntityType == ProductType.Tour)
            .OrderBy(product => product.Name);

        return CountDemand(tours, now).ToListAsync();
    }

    public Task<TourDemandCountsDto?> GetTourDemandOfOwnerAsync(Guid ownerId, Guid tourId, DateTime now)
    {
        var tours = _dbContext.Products
            .Where(product =>
                product.OwnerId == ownerId
                && product.Reference.EntityType == ProductType.Tour
                && product.Reference.EntityId == tourId);

        return CountDemand(tours, now).FirstOrDefaultAsync();
    }

    public Task<List<decimal>> GetTourPricesAsync()
    {
        return _dbContext.Products
            .Where(product => product.Reference.EntityType == ProductType.Tour)
            .Select(product => product.Price)
            .ToListAsync();
    }

    /// <summary>
    /// Counts tourists by their wishlists, so a tourist who added a tour several times counts
    /// once. A tourist bought from the list when an item of theirs was closed by a purchase; a
    /// settled adder has an item added at least the settling days ago, which holds exactly when
    /// their first addition does. The periods come from DemandAdvisor, which judges the counts.
    /// </summary>
    private IQueryable<TourDemandCountsDto> CountDemand(IQueryable<Product> tours, DateTime now)
    {
        var settledBefore = now.AddDays(-DemandAdvisor.SettlingDays);
        var recentFrom = now.AddDays(-DemandAdvisor.SalesPeriodDays);
        var earlierFrom = recentFrom.AddDays(-DemandAdvisor.SalesPeriodDays);

        return tours.Select(tour => new TourDemandCountsDto(
            tour.Reference.EntityId,
            tour.Name,
            _dbContext.Wishlists.Count(wishlist => wishlist.Items.Any(item =>
                item.Reference.EntityType == tour.Reference.EntityType
                && item.Reference.EntityId == tour.Reference.EntityId
                && item.RemovedAt == null)),
            _dbContext.Wishlists.Count(wishlist => wishlist.Items.Any(item =>
                item.Reference.EntityType == tour.Reference.EntityType
                && item.Reference.EntityId == tour.Reference.EntityId)),
            _dbContext.Wishlists.Count(wishlist => wishlist.Items.Any(item =>
                item.Reference.EntityType == tour.Reference.EntityType
                && item.Reference.EntityId == tour.Reference.EntityId
                && item.RemovalReason == WishlistRemovalReason.Purchased)),
            _dbContext.Wishlists.Count(wishlist => wishlist.Items.Any(item =>
                item.Reference.EntityType == tour.Reference.EntityType
                && item.Reference.EntityId == tour.Reference.EntityId
                && item.AddedAt <= settledBefore)),
            _dbContext.Wishlists.Count(wishlist =>
                wishlist.Items.Any(item =>
                    item.Reference.EntityType == tour.Reference.EntityType
                    && item.Reference.EntityId == tour.Reference.EntityId
                    && item.AddedAt <= settledBefore)
                && wishlist.Items.Any(item =>
                    item.Reference.EntityType == tour.Reference.EntityType
                    && item.Reference.EntityId == tour.Reference.EntityId
                    && item.RemovalReason == WishlistRemovalReason.Purchased)),
            _dbContext.Purchases.Count(purchase =>
                purchase.Reference.EntityType == tour.Reference.EntityType
                && purchase.Reference.EntityId == tour.Reference.EntityId
                && purchase.PurchasedAt > recentFrom),
            _dbContext.Purchases.Count(purchase =>
                purchase.Reference.EntityType == tour.Reference.EntityType
                && purchase.Reference.EntityId == tour.Reference.EntityId
                && purchase.PurchasedAt > earlierFrom
                && purchase.PurchasedAt <= recentFrom),
            _dbContext.Purchases.Count(purchase =>
                purchase.Reference.EntityType == tour.Reference.EntityType
                && purchase.Reference.EntityId == tour.Reference.EntityId),
            tour.Price,
            tour.ListedAt));
    }
}