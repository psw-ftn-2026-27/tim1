using Shared.Domain;

namespace Payment.Application.ScratchRewards;

public interface IScratchRewardReadRepository
{
    Task<PageResult<ScratchRewardDto>> GetOfOwnerAsync(Guid ownerId, DateOnly today, int page, int pageSize);

    /// <summary>The discounts of that date's rewards with pieces left that the user may get.</summary>
    Task<List<int>> GetAvailablePercentsAsync(Guid userId, DateOnly scratchDate);
}
