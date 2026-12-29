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

    // Only narrows the candidates, so automatic approvals do not push administrators' decisions out
    // of the 200; what counts as similar is decided in the domain.
    public Task<List<WithdrawalRequest>> GetLatestDecidedByAdministratorAsync()
    {
        return _dbContext.WithdrawalRequests
            .AsNoTracking()
            .Where(request => request.Decision != null && request.Decision.DecidedBy == DecisionMaker.Administrator)
            .OrderByDescending(request => request.Decision!.DecidedAt)
            .Take(200)
            .ToListAsync();
    }

    public void Add(WithdrawalRequest withdrawalRequest)
    {
        _dbContext.WithdrawalRequests.Add(withdrawalRequest);
    }
}
