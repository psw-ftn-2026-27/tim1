using Payment.Application.Products;
using Payment.Domain.ScratchRewards;
using Shared.Domain.Exceptions;

namespace Payment.Application.ScratchRewards;

public sealed class ScratchRewardsService
{
    private readonly IScratchRewardRepository _scratchRewardRepository;
    private readonly IProductRepository _productRepository;
    private readonly ScratchRewardOffering _scratchRewardOffering;
    private readonly ScratchCalendar _scratchCalendar;
    private readonly IUnitOfWork _unitOfWork;

    public ScratchRewardsService(
        IScratchRewardRepository scratchRewardRepository,
        IProductRepository productRepository,
        ScratchRewardOffering scratchRewardOffering,
        ScratchCalendar scratchCalendar,
        IUnitOfWork unitOfWork)
    {
        _scratchRewardRepository = scratchRewardRepository;
        _productRepository = productRepository;
        _scratchRewardOffering = scratchRewardOffering;
        _scratchCalendar = scratchCalendar;
        _unitOfWork = unitOfWork;
    }

    public async Task OfferRewardAsync(Guid ownerId, OfferRewardDto dto)
    {
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product is null)
        {
            throw new NotFoundException($"Product {dto.ProductId} is not registered.");
        }

        var rewardsOfProduct = await _scratchRewardRepository.GetNotWithdrawnOfProductAsync(product.Id);

        var reward = _scratchRewardOffering.Offer(
            ownerId, product, rewardsOfProduct, dto.Percent, dto.Quantity, DateTime.UtcNow);

        _scratchRewardRepository.Add(reward);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task WithdrawRewardAsync(Guid ownerId, Guid rewardId)
    {
        var reward = await _scratchRewardRepository.GetByIdAsync(rewardId);

        // A reward of another owner is hidden rather than refused, so its ID tells nothing.
        if (reward is null || reward.OwnerId != ownerId)
        {
            throw new NotFoundException($"Reward {rewardId} does not exist.");
        }

        reward.Withdraw(_scratchCalendar.DateOf(DateTime.UtcNow));

        await _unitOfWork.SaveChangesAsync();
    }
}
