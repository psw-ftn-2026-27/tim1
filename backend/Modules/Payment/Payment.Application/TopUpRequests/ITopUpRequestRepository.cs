using Payment.Domain.TopUpRequests;

namespace Payment.Application.TopUpRequests;

public interface ITopUpRequestRepository
{
    Task<TopUpRequest?> GetByIdAsync(Guid id);
    Task<List<TopUpRequest>> GetPendingAsync();
    Task<List<TopUpRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds);
    void Add(TopUpRequest topUpRequest);
}
