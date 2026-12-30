using Payment.Domain.PremiumSubscriptions;

namespace Payment.Application.PremiumSubscriptions;

public interface IPremiumSubscriptionRepository
{
    Task<PremiumSubscription?> GetByOwnerAsync(Guid ownerId);
    void Add(PremiumSubscription subscription);
}
