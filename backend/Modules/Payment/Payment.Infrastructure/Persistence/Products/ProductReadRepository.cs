using Microsoft.EntityFrameworkCore;
using Payment.Application.ProductCatalog;
using Payment.Application.Products;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductReadRepository : IProductReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ProductReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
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
