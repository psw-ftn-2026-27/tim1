using Payment.Domain.TopUpRequests;

namespace Payment.Application.TopUpRequests;

public interface ITopUpRequestRepository
{
    Task<TopUpRequest?> GetByIdAsync(Guid id);
    Task<List<TopUpRequest>> GetPendingAsync();
    Task<List<TopUpRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds);
    /// <summary>The last 200 top-ups decided by an administrator with a record, newest decision first, not tracked.</summary>
    Task<List<TopUpRequest>> GetLatestDecidedByAdministratorAsync();
    void Add(TopUpRequest topUpRequest);
}
