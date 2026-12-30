using Payment.Application.Wallets;
using Payment.Domain.PremiumSubscriptions;

namespace Payment.Application.PremiumSubscriptions;

public sealed class PremiumSubscriptionsQueries
{
    private readonly IPremiumSubscriptionRepository _premiumSubscriptionRepository;
    private readonly IWalletReadRepository _walletReadRepository;

    public PremiumSubscriptionsQueries(
        IPremiumSubscriptionRepository premiumSubscriptionRepository,
        IWalletReadRepository walletReadRepository)
    {
        _premiumSubscriptionRepository = premiumSubscriptionRepository;
        _walletReadRepository = walletReadRepository;
    }

    /// <summary>
    /// The subscription of the owner and the money they can pay with. An owner who has no
    /// subscription is shown the state of a new one, which is never stored.
    /// </summary>
    public async Task<PremiumSubscriptionDto> GetSubscriptionAsync(Guid ownerId)
    {
        var subscription = await _premiumSubscriptionRepository.GetByOwnerAsync(ownerId)
            ?? new PremiumSubscription(ownerId);
        var availableBalance = await _walletReadRepository.GetAvailableBalanceAsync(ownerId);
        var now = DateTime.UtcNow;

        return new PremiumSubscriptionDto(
            subscription.IsPremiumAt(now),
            subscription.TrialEndsAt,
            subscription.CanStartTrial(),
            PremiumSubscription.MonthlyPrice,
            subscription.ExpiresAt,
            subscription.PaidUntil is not null,
            subscription.IsExpiringSoonAt(now),
            availableBalance);
    }
}
