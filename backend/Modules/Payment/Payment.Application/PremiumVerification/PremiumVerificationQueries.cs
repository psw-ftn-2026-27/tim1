using Payment.Application.PremiumSubscriptions;

namespace Payment.Application.PremiumVerification;

/// <summary>
/// Answers whether a venue owner is premium right now. The module that gives premium accounts
/// something extra asks this through Payment's contract, because the subscription is Payment's
/// own record.
/// </summary>
public sealed class PremiumVerificationQueries
{
    private readonly IPremiumSubscriptionRepository _premiumSubscriptionRepository;

    public PremiumVerificationQueries(IPremiumSubscriptionRepository premiumSubscriptionRepository)
    {
        _premiumSubscriptionRepository = premiumSubscriptionRepository;
    }

    public async Task<bool> IsPremiumAsync(Guid ownerId)
    {
        var subscription = await _premiumSubscriptionRepository.GetByOwnerAsync(ownerId);

        return subscription is not null && subscription.IsPremiumAt(DateTime.UtcNow);
    }
}
