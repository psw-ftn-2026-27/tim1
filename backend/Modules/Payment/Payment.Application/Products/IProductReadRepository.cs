using Payment.Application.DemandAnalytics;
using Payment.Application.ProductCatalog;
using Payment.Domain.Products;
using Shared.Domain;

namespace Payment.Application.Products;

public interface IProductReadRepository
{
    /// <summary>
    /// One page of the offer, as the customer asked for it: filtered, sorted and paged in the
    /// database, so the server never loads the whole offer to answer. Every row carries the
    /// discount of the promotion that applies at the moment of the read, if one does, and the
    /// three marks that depend on the customer. The promotional price is left empty, because it
    /// is derived in the domain and never in SQL.
    /// </summary>
    Task<PageResult<ProductDto>> GetCatalogPageAsync(
        Guid viewerId, bool onlyDiscounted, ProductSortOrder sort, int page, int pageSize);

    Task<List<ProductDto>> SearchProductsAsync(decimal? minPrice, decimal? maxPrice, ProductType? type);
    Task<List<OwnedProductDto>> GetOwnedProductsAsync(Guid ownerId);

    /// <summary>The tours of the owner that have a price, so a discount on them means something.</summary>
    Task<List<OwnedProductDto>> GetOwnedPricedToursAsync(Guid ownerId);
    Task<List<TourDemandCountsDto>> GetTourDemandsOfOwnerAsync(Guid ownerId, DateTime now);
    Task<TourDemandCountsDto?> GetTourDemandOfOwnerAsync(Guid ownerId, Guid tourId, DateTime now);
    Task<List<decimal>> GetTourPricesAsync();
}
