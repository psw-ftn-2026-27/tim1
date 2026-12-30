using Payment.Domain.Coupons;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.ScratchRewards;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ScratchCards;

/// <summary>
/// Draws what a user gets for scratching today's card. Every remaining piece of a reward the user
/// may get has the same chance, so a reward with more pieces left comes up more often. Nobody wins
/// a discount on their own tour or on a tour they already bought. The randomness is handed in, so
/// the draw can be tested.
/// </summary>
public sealed class ScratchCardDraw
{
    private readonly ScratchCalendar _scratchCalendar;

    public ScratchCardDraw(ScratchCalendar scratchCalendar)
    {
        _scratchCalendar = scratchCalendar;
    }

    public ScratchDraw Draw(
        Guid userId,
        IReadOnlyList<ScratchReward> todaysRewards,
        IReadOnlyList<Product> products,
        IReadOnlyList<Purchase> ownedPurchases,
        DateTime utcNow,
        Random random)
    {
        if (!_scratchCalendar.IsScratchDay(utcNow))
        {
            throw new DomainException("Today is not a scratch day.");
        }

        var today = _scratchCalendar.DateOf(utcNow);
        var available = todaysRewards
            .Where(reward => reward.StatusOn(today) == ScratchRewardStatus.Running
                && reward.GivenCount < reward.Quantity
                && products.Any(product => product.Id == reward.ProductId
                    && product.OwnerId != userId
                    && ownedPurchases.All(purchase => purchase.Reference != product.Reference)))
            .ToList();
        if (available.Count == 0)
        {
            throw new DomainException("There is no reward left for you today.");
        }

        var reward = PickByRemainingPieces(available, random);
        var pieceNumber = reward.Give(today);
        var coupon = new Coupon(
            reward.OwnerId, reward.ProductId, reward.Percent, _scratchCalendar.CouponExpiry(today), userId);
        var card = new ScratchCard(userId, today, reward.Id, coupon.Id, pieceNumber, utcNow);

        return new ScratchDraw(card, coupon);
    }

    /// <summary>Picks one piece among all that are left and returns the reward it belongs to.</summary>
    private static ScratchReward PickByRemainingPieces(IReadOnlyList<ScratchReward> rewards, Random random)
    {
        var piece = random.Next(rewards.Sum(reward => reward.Quantity - reward.GivenCount));

        var index = 0;
        while (piece >= rewards[index].Quantity - rewards[index].GivenCount)
        {
            piece -= rewards[index].Quantity - rewards[index].GivenCount;
            index++;
        }

        return rewards[index];
    }
}
