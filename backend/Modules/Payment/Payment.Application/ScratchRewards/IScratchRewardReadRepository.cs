using Shared.Domain;

namespace Payment.Application.ScratchRewards;

public interface IScratchRewardReadRepository
{
    Task<PageResult<ScratchRewardDto>> GetOfOwnerAsync(Guid ownerId, DateOnly today, int page, int pageSize);
}
