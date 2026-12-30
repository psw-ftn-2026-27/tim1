using Payment.Domain.ScratchRewards;

namespace Payment.Application.ScratchRewards;

public interface IScratchRewardRepository
{
    Task<ScratchReward?> GetByIdAsync(Guid id);
    Task<List<ScratchReward>> GetNotWithdrawnOfProductAsync(Guid productId);
    Task<List<ScratchReward>> GetNotWithdrawnOfDateAsync(DateOnly scratchDate);
    void Add(ScratchReward reward);
}
