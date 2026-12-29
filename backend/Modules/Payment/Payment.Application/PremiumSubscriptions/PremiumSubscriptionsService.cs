using Payment.Domain.PremiumSubscriptions;

namespace Payment.Application.PremiumSubscriptions;

public sealed class PremiumSubscriptionsService
{
    private readonly IPremiumSubscriptionRepository _premiumSubscriptionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PremiumSubscriptionsService(
        IPremiumSubscriptionRepository premiumSubscriptionRepository,
        IUnitOfWork unitOfWork)
    {
        _premiumSubscriptionRepository = premiumSubscriptionRepository;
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
}
