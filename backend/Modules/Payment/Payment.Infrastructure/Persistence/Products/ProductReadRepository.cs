using Microsoft.EntityFrameworkCore;
using Payment.Application.DemandAnalytics;
using Payment.Application.ProductCatalog;
using Payment.Application.Products;
using Payment.Domain.Products;
using Payment.Domain.Wishlists;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductReadRepository : IProductReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ProductReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ProductDto>> GetProductsAsync()
    {
        return SearchProductsAsync(null, null, null);
    }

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
                product.OwnerId,
                "",
                false,
                false,
                false))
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
