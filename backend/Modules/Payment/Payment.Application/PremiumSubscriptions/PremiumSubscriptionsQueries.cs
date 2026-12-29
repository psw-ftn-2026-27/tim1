using Payment.Domain.PremiumSubscriptions;

namespace Payment.Application.PremiumSubscriptions;

public sealed class PremiumSubscriptionsQueries
{
    private readonly IPremiumSubscriptionRepository _premiumSubscriptionRepository;

    public PremiumSubscriptionsQueries(IPremiumSubscriptionRepository premiumSubscriptionRepository)
    {
        _premiumSubscriptionRepository = premiumSubscriptionRepository;
    }

    /// <summary>
    /// The subscription of the owner. An owner who has none is shown the state of a new one,
    /// which is never stored.
    /// </summary>
    public async Task<PremiumSubscriptionDto> GetSubscriptionAsync(Guid ownerId)
    {
        var subscription = await _premiumSubscriptionRepository.GetByOwnerAsync(ownerId)
            ?? new PremiumSubscription(ownerId);

        return new PremiumSubscriptionDto(
            subscription.IsPremiumAt(DateTime.UtcNow),
            subscription.TrialEndsAt,
            subscription.CanStartTrial(),
            PremiumSubscription.MonthlyPrice);
    }
}
