using Payment.Domain.WithdrawalRequests;

namespace Payment.Application.WithdrawalRequests;

public interface IWithdrawalRequestRepository
{
    Task<WithdrawalRequest?> GetByIdAsync(Guid id);
    Task<List<WithdrawalRequest>> GetPendingAsync();
    Task<List<WithdrawalRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds);
    void Add(WithdrawalRequest withdrawalRequest);
}
