using Payment.Domain.WithdrawalRequests;

namespace Payment.Application.WithdrawalRequests;

public interface IWithdrawalRequestRepository
{
    Task<WithdrawalRequest?> GetByIdAsync(Guid id);
    Task<List<WithdrawalRequest>> GetPendingAsync();
    Task<List<WithdrawalRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds);
    /// <summary>The last 200 withdrawals decided by an administrator with a record, newest decision first, not tracked.</summary>
    Task<List<WithdrawalRequest>> GetLatestDecidedByAdministratorAsync();
    void Add(WithdrawalRequest withdrawalRequest);
}
