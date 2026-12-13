using Payment.Application.Products;
using Payment.Domain.Promotions;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.Promotions;

public sealed class PromotionsQueries
{
    private readonly IPromotionReadRepository _promotionReadRepository;
    private readonly IPromotionRepository _promotionRepository;
    private readonly IProductRepository _productRepository;
    private readonly IProductReadRepository _productReadRepository;

    public PromotionsQueries(
        IPromotionReadRepository promotionReadRepository,
        IPromotionRepository promotionRepository,
        IProductRepository productRepository,
        IProductReadRepository productReadRepository)
    {
        _promotionReadRepository = promotionReadRepository;
        _promotionRepository = promotionRepository;
        _productRepository = productRepository;
        _productReadRepository = productReadRepository;
    }

    public Task<PageResult<PromotionDto>> GetPromotionsAsync(Guid ownerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _promotionReadRepository.GetOfOwnerAsync(ownerId, page, pageSize);
    }

    /// <summary>
    /// The one promotion the form that changes it shows. It is read through the aggregate,
    /// because it is a single row and the owner has to be checked; a promotion of another owner
    /// is hidden rather than refused, so its ID tells nothing.
    /// </summary>
    public async Task<PromotionDto> GetPromotionAsync(Guid ownerId, Guid promotionId)
    {
        var promotion = await _promotionRepository.GetByIdAsync(promotionId);
        if (promotion is null || promotion.OwnerId != ownerId)
        {
            throw new NotFoundException($"Promotion {promotionId} does not exist.");
        }

        var product = await _productRepository.GetByIdAsync(promotion.ProductId);

        return new PromotionDto(
            promotion.Id,
            promotion.ProductId,
            product?.Name ?? string.Empty,
            promotion.Percent,
            promotion.Period.StartsAt,
            promotion.Period.EndsAt,
            promotion.StatusAt(DateTime.UtcNow));
    }

    public Task<List<OwnedProductDto>> GetOwnedProductsAsync(Guid ownerId)
    {
        return _productReadRepository.GetOwnedProductsAsync(ownerId);
    }
}
