using Payment.Application.Products;
using Payment.Domain.ScratchRewards;
using Shared.Domain;

namespace Payment.Application.ScratchRewards;

public sealed class ScratchRewardsQueries
{
    private readonly IScratchRewardReadRepository _scratchRewardReadRepository;
    private readonly IProductReadRepository _productReadRepository;
    private readonly ScratchCalendar _scratchCalendar;

    public ScratchRewardsQueries(
        IScratchRewardReadRepository scratchRewardReadRepository,
        IProductReadRepository productReadRepository,
        ScratchCalendar scratchCalendar)
    {
        _scratchRewardReadRepository = scratchRewardReadRepository;
        _productReadRepository = productReadRepository;
        _scratchCalendar = scratchCalendar;
    }

    public Task<PageResult<ScratchRewardDto>> GetRewardsAsync(Guid ownerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _scratchRewardReadRepository.GetOfOwnerAsync(
            ownerId, _scratchCalendar.DateOf(DateTime.UtcNow), page, pageSize);
    }

    public async Task<RewardOfferDto> GetRewardOfferAsync(Guid ownerId)
    {
        var tours = await _productReadRepository.GetOwnedPricedToursAsync(ownerId);

        return new RewardOfferDto(_scratchCalendar.NextScratchDate(DateTime.UtcNow), tours);
    }
}
