using Payment.Application.Wallets;
using Payment.Domain.PremiumSubscriptions;
using Payment.Domain.Wallets;

namespace Payment.Application.PremiumSubscriptions;

public sealed class PremiumSubscriptionsService
{
    private readonly IPremiumSubscriptionRepository _premiumSubscriptionRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PremiumSubscriptionsService(
        IPremiumSubscriptionRepository premiumSubscriptionRepository,
        IWalletRepository walletRepository,
        IUnitOfWork unitOfWork)
    {
        _premiumSubscriptionRepository = premiumSubscriptionRepository;
        _walletRepository = walletRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task StartTrialAsync(Guid ownerId)
    {
        var subscription = await _premiumSubscriptionRepository.GetByOwnerAsync(ownerId);
        if (subscription is null)
        {
            subscription = new PremiumSubscription(ownerId);
            _premiumSubscriptionRepository.Add(subscription);
        }

        subscription.StartTrial(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    /// <summary>
    /// Pays for one month of premium from the owner's wallet. The payment and the longer
    /// subscription are saved together, so a refused payment changes nothing.
    /// </summary>
    public async Task PayMonthAsync(Guid ownerId)
    {
        var wallet = await _walletRepository.GetByOwnerAsync(ownerId);
        if (wallet is null)
        {
            wallet = new Wallet(ownerId);
            _walletRepository.Add(wallet);
        }

        var subscription = await _premiumSubscriptionRepository.GetByOwnerAsync(ownerId);
        if (subscription is null)
        {
            subscription = new PremiumSubscription(ownerId);
            _premiumSubscriptionRepository.Add(subscription);
        }

        wallet.PayForSubscription(PremiumSubscription.MonthlyPrice);
        subscription.AddPaidMonth(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
