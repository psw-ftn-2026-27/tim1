using Payment.Application.DemandAnalytics;
using Payment.Application.ProductCatalog;
using Payment.Domain.Products;

namespace Payment.Application.Products;

public interface IProductReadRepository
{
    Task<List<ProductDto>> GetProductsAsync();
    Task<List<ProductDto>> SearchProductsAsync(decimal? minPrice, decimal? maxPrice, ProductType? type);
    Task<List<TourDemandCountsDto>> GetTourDemandsOfOwnerAsync(Guid ownerId, DateTime now);
    Task<TourDemandCountsDto?> GetTourDemandOfOwnerAsync(Guid ownerId, Guid tourId, DateTime now);
    Task<List<decimal>> GetTourPricesAsync();
}
