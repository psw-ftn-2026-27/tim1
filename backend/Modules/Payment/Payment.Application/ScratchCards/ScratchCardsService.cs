using Payment.Application.Coupons;
using Payment.Application.Products;
using Payment.Application.Purchases;
using Payment.Application.ScratchRewards;
using Payment.Domain.ScratchCards;
using Payment.Domain.ScratchRewards;

namespace Payment.Application.ScratchCards;

public sealed class ScratchCardsService
{
    private readonly IScratchCardRepository _scratchCardRepository;
    private readonly IScratchRewardRepository _scratchRewardRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPurchaseRepository _purchaseRepository;
    private readonly ICouponRepository _couponRepository;
    private readonly ScratchCardDraw _scratchCardDraw;
    private readonly ScratchCalendar _scratchCalendar;
    private readonly IUnitOfWork _unitOfWork;

    public ScratchCardsService(
        IScratchCardRepository scratchCardRepository,
        IScratchRewardRepository scratchRewardRepository,
        IProductRepository productRepository,
        IPurchaseRepository purchaseRepository,
        ICouponRepository couponRepository,
        ScratchCardDraw scratchCardDraw,
        ScratchCalendar scratchCalendar,
        IUnitOfWork unitOfWork)
    {
        _scratchCardRepository = scratchCardRepository;
        _scratchRewardRepository = scratchRewardRepository;
        _productRepository = productRepository;
        _purchaseRepository = purchaseRepository;
        _couponRepository = couponRepository;
        _scratchCardDraw = scratchCardDraw;
        _scratchCalendar = scratchCalendar;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Scratches the user's card of today. A repeated request changes nothing, so the user keeps
    /// the reward they got first. The given piece, the card and the coupon are written by one save.
    /// </summary>
    public async Task ScratchTodayAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var card = await _scratchCardRepository.GetByUserAndDateAsync(userId, _scratchCalendar.DateOf(now));
        if (card is not null)
        {
            return;
        }

        var rewards = await _scratchRewardRepository.GetNotWithdrawnOfDateAsync(_scratchCalendar.DateOf(now));
        var products = await _productRepository.GetByIdsAsync(rewards.Select(reward => reward.ProductId).ToList());
        var ownedPurchases = await _purchaseRepository.GetOfBuyerAsync(
            userId, products.Select(product => product.Reference).ToList());

        var draw = _scratchCardDraw.Draw(userId, rewards, products, ownedPurchases, now, Random.Shared);

        _scratchCardRepository.Add(draw.Card);
        _couponRepository.Add(draw.Coupon);
        await _unitOfWork.SaveChangesAsync();
    }
}
