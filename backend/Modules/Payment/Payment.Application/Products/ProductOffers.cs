using Payment.Application.Promotions;
using Payment.Domain.Products;
using Payment.Domain.Promotions;

namespace Payment.Application.Products;

/// <summary>
/// Loads products together with the promotion each one is on. The cart, the price of a cart and
/// the checkout all need that same pair, and reading it is two reads that belong together, so
/// they live here once instead of three times over. Loading only: which promotion applies is
/// the promotion's own answer (<see cref="Promotion.StatusAt"/>) and what the product then
/// costs is <see cref="PromotionPricing"/>'s.
/// </summary>
public sealed class ProductOffers
{
    private readonly IProductRepository _productRepository;
    private readonly IPromotionRepository _promotionRepository;

    public ProductOffers(IProductRepository productRepository, IPromotionRepository promotionRepository)
    {
        _productRepository = productRepository;
        _promotionRepository = promotionRepository;
    }

    /// <summary>
    /// The products those references stand for, each with its promotion. A reference no product
    /// answers is simply absent, so a caller that requires every one of them says so itself.
    /// </summary>
    public async Task<List<OfferedProduct>> GetByReferencesAsync(
        IReadOnlyList<ProductReference> references, DateTime moment)
    {
        var products = await _productRepository.GetByReferencesAsync(references);

        var promotions = await _promotionRepository.GetActiveForProductsAsync(
            [.. products.Select(product => product.Id)]);

        return
        [
            .. products.Select(product => new OfferedProduct(
                product,
                promotions.FirstOrDefault(promotion =>
                    promotion.ProductId == product.Id
                    && promotion.StatusAt(moment) == PromotionStatus.Running)))
        ];
    }
}
