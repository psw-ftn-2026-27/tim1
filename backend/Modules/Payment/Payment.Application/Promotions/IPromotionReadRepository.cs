using Shared.Domain;

namespace Payment.Application.Promotions;

public interface IPromotionReadRepository
{
    Task<PageResult<PromotionDto>> GetOfOwnerAsync(Guid ownerId, int page, int pageSize);
}
