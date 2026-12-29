using Microsoft.EntityFrameworkCore;
using Payment.Application.TopUpRequests;
using Payment.Domain.Requests;
using Payment.Domain.TopUpRequests;

namespace Payment.Infrastructure.Persistence.TopUpRequests;

internal sealed class TopUpRequestRepository : ITopUpRequestRepository
{
    private readonly PaymentDbContext _dbContext;

    public TopUpRequestRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TopUpRequest?> GetByIdAsync(Guid id)
    {
        return _dbContext.TopUpRequests.FirstOrDefaultAsync(topUpRequest => topUpRequest.Id == id);
    }

    public Task<List<TopUpRequest>> GetPendingAsync()
    {
        return _dbContext.TopUpRequests.Where(topUpRequest => topUpRequest.Status == WalletRequestStatus.Pending).ToListAsync();
    }

    public Task<List<TopUpRequest>> GetByWalletsAsync(IReadOnlyCollection<Guid> walletIds)
    {
        return _dbContext.TopUpRequests.Where(topUpRequest => walletIds.Contains(topUpRequest.WalletId)).ToListAsync();
    }

    public void Add(TopUpRequest topUpRequest)
    {
        _dbContext.TopUpRequests.Add(topUpRequest);
    }
}
