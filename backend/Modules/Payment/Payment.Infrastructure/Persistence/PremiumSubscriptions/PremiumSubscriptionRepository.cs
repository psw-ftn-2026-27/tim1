using Microsoft.EntityFrameworkCore;
using Payment.Application.PremiumSubscriptions;
using Payment.Domain.PremiumSubscriptions;

namespace Payment.Infrastructure.Persistence.PremiumSubscriptions;

internal sealed class PremiumSubscriptionRepository : IPremiumSubscriptionRepository
{
    private readonly PaymentDbContext _dbContext;

    public PremiumSubscriptionRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PremiumSubscription?> GetByOwnerAsync(Guid ownerId)
    {
        return _dbContext.PremiumSubscriptions
            .FirstOrDefaultAsync(subscription => subscription.OwnerId == ownerId);
    }

    public void Add(PremiumSubscription subscription)
    {
        _dbContext.PremiumSubscriptions.Add(subscription);
    }
}
