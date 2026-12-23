using Identity.Contracts;
using Payment.Application.Products;
using Payment.Domain.Products;
using Payment.Domain.Promotions;
using Shared.Domain;

namespace Payment.Application.ProductCatalog;

public sealed class ProductCatalogQueries
{
    /// <summary>Stands in for the name of an owner that Identity no longer knows.</summary>
    public const string UnknownOwnerName = "Unknown owner";

    private readonly IProductReadRepository _productReadRepository;
    private readonly PromotionPricing _promotionPricing;
    private readonly IIdentityApi _identityApi;

    public ProductCatalogQueries(
        IProductReadRepository productReadRepository,
        PromotionPricing promotionPricing,
        IIdentityApi identityApi)
    {
        _productReadRepository = productReadRepository;
        _promotionPricing = promotionPricing;
        _identityApi = identityApi;
    }

    /// <summary>
    /// One page of the offer as one customer sees it, in the order and the selection they asked
    /// for. Every product carries whether that customer has already bought it, whether it is
    /// waiting in their cart, and whether it is on their wishlist. The database filters, sorts
    /// and pages; the promotional price is derived here, over the rows of that one page, because
    /// money arithmetic belongs to the domain.
    /// </summary>
    public async Task<PageResult<ProductDto>> GetProductsAsync(
        Guid viewerId, bool onlyDiscounted, ProductSortOrder sort, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var offer = await _productReadRepository.GetCatalogPageAsync(
            viewerId, onlyDiscounted, sort, page, pageSize);
        var named = await WithOwnerNamesAsync(offer.Items);

        var priced = named
            .Select(product => product.PromotionPercent is null
                ? product
                : product with
                {
                    PromotionalPrice = _promotionPricing.PriceOf(
                        product.Price, product.PromotionPercent.Value)
                })
            .ToList();

        return new PageResult<ProductDto>(priced, offer.TotalCount);
    }

    public async Task<List<ProductDto>> SearchProductsAsync(decimal? minPrice, decimal? maxPrice, ProductType? type)
    {
        var products = await _productReadRepository.SearchProductsAsync(minPrice, maxPrice, type);

        return await WithOwnerNamesAsync(products);
    }

    private async Task<List<ProductDto>> WithOwnerNamesAsync(List<ProductDto> products)
    {
        var owners = await _identityApi.GetUsersAsync(
            products.Select(product => product.OwnerId).Distinct().ToList());
        var ownerNames = owners.ToDictionary(owner => owner.Id, owner => owner.DisplayName);

        return products
            .Select(product => product with
            {
                OwnerName = ownerNames.GetValueOrDefault(product.OwnerId, UnknownOwnerName)
            })
            .ToList();
    }
}
