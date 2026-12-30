using Microsoft.EntityFrameworkCore;
using Payment.Application.ScratchRewards;
using Payment.Domain.ScratchRewards;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.ScratchRewards;

internal sealed class ScratchRewardReadRepository : IScratchRewardReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ScratchRewardReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The status mirrors ScratchReward.StatusOn, because a list is projected and never loads aggregates.
    public async Task<PageResult<ScratchRewardDto>> GetOfOwnerAsync(
        Guid ownerId, DateOnly today, int page, int pageSize)
    {
        var rewards = _dbContext.ScratchRewards.Where(reward => reward.OwnerId == ownerId);
        var totalCount = await rewards.CountAsync();

        var items = await rewards
            .Join(
                _dbContext.Products,
                reward => reward.ProductId,
                product => product.Id,
                (reward, product) => new { reward, product })
            .OrderByDescending(pair => pair.reward.ScratchDate)
            .ThenBy(pair => pair.product.Name)
            .ThenBy(pair => pair.reward.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(pair => new ScratchRewardDto(
                pair.reward.Id,
                pair.product.Name,
                pair.reward.Percent,
                pair.reward.ScratchDate,
                pair.reward.GivenCount,
                pair.reward.Quantity,
                pair.reward.WithdrawnOn != null ? ScratchRewardStatus.Withdrawn
                    : pair.reward.ScratchDate > today ? ScratchRewardStatus.Scheduled
                    : pair.reward.ScratchDate == today ? ScratchRewardStatus.Running
                    : ScratchRewardStatus.Finished))
            .ToListAsync();

        return new PageResult<ScratchRewardDto>(items, totalCount);
    }

    // Who may get what mirrors ScratchCardDraw, which decides when the card is scratched.
    public Task<List<int>> GetAvailablePercentsAsync(Guid userId, DateOnly scratchDate)
    {
        var query =
            from reward in _dbContext.ScratchRewards
            join product in _dbContext.Products on reward.ProductId equals product.Id
            where reward.ScratchDate == scratchDate
                && reward.WithdrawnOn == null
                && reward.GivenCount < reward.Quantity
                && product.OwnerId != userId
                && !_dbContext.Purchases.Any(purchase =>
                    purchase.BuyerId == userId
                    && purchase.Reference.EntityType == product.Reference.EntityType
                    && purchase.Reference.EntityId == product.Reference.EntityId)
            select reward.Percent;

        return query.ToListAsync();
    }
}
