using Microsoft.EntityFrameworkCore;
using Payment.Application.ScratchRewards;
using Payment.Domain.ScratchRewards;

namespace Payment.Infrastructure.Persistence.ScratchRewards;

internal sealed class ScratchRewardRepository : IScratchRewardRepository
{
    private readonly PaymentDbContext _dbContext;

    public ScratchRewardRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ScratchReward?> GetByIdAsync(Guid id)
    {
        return _dbContext.ScratchRewards.FirstOrDefaultAsync(reward => reward.Id == id);
    }

    public Task<List<ScratchReward>> GetNotWithdrawnOfProductAsync(Guid productId)
    {
        return _dbContext.ScratchRewards
            .Where(reward => reward.ProductId == productId && reward.WithdrawnOn == null)
            .ToListAsync();
    }

    public Task<List<ScratchReward>> GetNotWithdrawnOfDateAsync(DateOnly scratchDate)
    {
        return _dbContext.ScratchRewards
            .Where(reward => reward.ScratchDate == scratchDate && reward.WithdrawnOn == null)
            .ToListAsync();
    }

    public void Add(ScratchReward reward)
    {
        _dbContext.ScratchRewards.Add(reward);
    }
}
