using Payment.Application.Products;
using Payment.Domain.Promotions;
using Shared.Domain.Exceptions;

namespace Payment.Application.Promotions;

public sealed class PromotionsService
{
    private readonly IPromotionRepository _promotionRepository;
    private readonly IProductRepository _productRepository;
    private readonly PromotionScheduling _promotionScheduling;
    private readonly IUnitOfWork _unitOfWork;

    public PromotionsService(
        IPromotionRepository promotionRepository,
        IProductRepository productRepository,
        PromotionScheduling promotionScheduling,
        IUnitOfWork unitOfWork)
    {
        _promotionRepository = promotionRepository;
        _productRepository = productRepository;
        _promotionScheduling = promotionScheduling;
        _unitOfWork = unitOfWork;
    }

    public async Task StartPromotionAsync(Guid ownerId, StartPromotionDto dto)
    {
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product is null)
        {
            throw new NotFoundException($"Product {dto.ProductId} is not registered.");
        }

        var promotionsOfProduct = await _promotionRepository.GetUnfinishedOfProductAsync(product.Id);

        var promotion = _promotionScheduling.Schedule(
            ownerId, product, promotionsOfProduct, dto.Percent, new PromotionPeriod(dto.StartsAt, dto.EndsAt));

        _promotionRepository.Add(promotion);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangePromotionAsync(Guid ownerId, Guid promotionId, ChangePromotionDto dto)
    {
        var promotion = await GetOwnPromotionAsync(ownerId, promotionId);
        var promotionsOfProduct = await _promotionRepository.GetUnfinishedOfProductAsync(promotion.ProductId);

        _promotionScheduling.Change(
            promotion, promotionsOfProduct, dto.Percent, new PromotionPeriod(dto.StartsAt, dto.EndsAt));

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CancelPromotionAsync(Guid ownerId, Guid promotionId)
    {
        var promotion = await GetOwnPromotionAsync(ownerId, promotionId);

        promotion.Cancel(DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync();
    }

    /// <summary>A promotion of another owner is hidden rather than refused, so its ID tells nothing.</summary>
    private async Task<Promotion> GetOwnPromotionAsync(Guid ownerId, Guid promotionId)
    {
        var promotion = await _promotionRepository.GetByIdAsync(promotionId);
        if (promotion is null || promotion.OwnerId != ownerId)
        {
            throw new NotFoundException($"Promotion {promotionId} does not exist.");
        }

        return promotion;
    }
}
