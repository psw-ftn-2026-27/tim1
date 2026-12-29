using Microsoft.EntityFrameworkCore;
using Payment.Application.WithdrawalRequests;
using Payment.Domain.Requests;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Infrastructure.Persistence.WithdrawalRequests;

internal sealed class WithdrawalRequestRepository : IWithdrawalRequestRepository
{
    private readonly PaymentDbContext _dbContext;

    public WithdrawalRequestRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<WithdrawalRequest?> GetByIdAsync(Guid id)
    {
        return _dbContext.WithdrawalRequests.FirstOrDefaultAsync(withdrawalRequest => withdrawalRequest.Id == id);
    }

    public Task<List<WithdrawalRequest>> GetPendingAsync()
    {
        return _dbContext.WithdrawalRequests.Where(withdrawalRequest => withdrawalRequest.Status == WalletRequestStatus.Pending).ToListAsync();
    }

    public Task<List<WithdrawalRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds)
    {
        return _dbContext.WithdrawalRequests.Where(withdrawalRequest => walletIds.Contains(withdrawalRequest.WalletId)).ToListAsync();
    }

    public void Add(WithdrawalRequest withdrawalRequest)
    {
        _dbContext.WithdrawalRequests.Add(withdrawalRequest);
    }
}
