using Identity.Contracts;
using Payment.Application.Products;
using Payment.Application.Promotions;
using Payment.Application.Purchases;
using Payment.Application.ShoppingCarts;
using Payment.Application.Wishlists;
using Payment.Domain.Products;
using Payment.Domain.Promotions;

namespace Payment.Application.ProductCatalog;

public sealed class ProductCatalogQueries
{
    /// <summary>Stands in for the name of an owner that Identity no longer knows.</summary>
    public const string UnknownOwnerName = "Unknown owner";

    private readonly IProductReadRepository _productReadRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPromotionRepository _promotionRepository;
    private readonly PromotionPricing _promotionPricing;
    private readonly IShoppingCartReadRepository _cartReadRepository;
    private readonly IPurchaseReadRepository _purchaseReadRepository;
    private readonly IWishlistReadRepository _wishlistReadRepository;
    private readonly IIdentityApi _identityApi;

    public ProductCatalogQueries(
        IProductReadRepository productReadRepository,
        IProductRepository productRepository,
        IPromotionRepository promotionRepository,
        PromotionPricing promotionPricing,
        IShoppingCartReadRepository cartReadRepository,
        IPurchaseReadRepository purchaseReadRepository,
        IWishlistReadRepository wishlistReadRepository,
        IIdentityApi identityApi)
    {
        _productReadRepository = productReadRepository;
        _productRepository = productRepository;
        _promotionRepository = promotionRepository;
        _promotionPricing = promotionPricing;
        _cartReadRepository = cartReadRepository;
        _purchaseReadRepository = purchaseReadRepository;
        _wishlistReadRepository = wishlistReadRepository;
        _identityApi = identityApi;
    }

    /// <summary>
    /// The whole offer as one customer sees it: every product carries whether that customer has
    /// already bought it, whether it is waiting in their cart, and whether it is on their wishlist.
    /// The products and their promotions are loaded as aggregates, because the promotional price
    /// is derived in the domain and never in SQL; the offer is not paged, so it loads all of them.
    /// </summary>
    public async Task<List<ProductDto>> GetProductsAsync(Guid viewerId)
    {
        var products = await _productRepository.GetAllAsync();
        var promotions = await _promotionRepository.GetActiveForProductsAsync(
            [.. products.Select(product => product.Id)]);
        var now = DateTime.UtcNow;

        var offer = products.Select(product => ToDto(product, promotions, now)).ToList();
        var named = await WithOwnerNamesAsync(offer);

        var purchased = await _purchaseReadRepository.GetPurchasedReferencesAsync(viewerId);
        var inCart = await _cartReadRepository.GetItemReferencesAsync(viewerId);
        var inWishlist = await _wishlistReadRepository.GetOpenItemReferencesAsync(viewerId);

        return named
            .Select(product => product with
            {
                Purchased = purchased.Any(reference => Matches(reference, product)),
                InCart = inCart.Any(reference => Matches(reference, product)),
                InWishlist = inWishlist.Any(reference => Matches(reference, product))
            })
            .ToList();
    }

    private ProductDto ToDto(Product product, IReadOnlyList<Promotion> promotions, DateTime now)
    {
        var promotion = _promotionPricing.PromotionFor(product, promotions, now);

        return new ProductDto(
            product.Id,
            product.Reference.EntityType,
            product.Reference.EntityId,
            product.Name,
            product.Price,
            promotion is null ? null : _promotionPricing.PriceOf(product, promotions, now),
            promotion?.Percent,
            promotion?.Period.EndsAt,
            product.OwnerId,
            "",
            false,
            false,
            false);
    }

    private static bool Matches(ProductReferenceDto reference, ProductDto product)
    {
        return reference.Type == product.Type && reference.EntityId == product.EntityId;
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
