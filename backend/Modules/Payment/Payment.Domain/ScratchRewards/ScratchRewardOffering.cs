using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ScratchRewards;

/// <summary>
/// Makes a reward, but only over a priced tour of its author and only one per tour and date. A
/// reward alone cannot tell, because it never sees the product or the other rewards. The date is
/// asked from the calendar here, so a caller cannot hand over a wrong one.
/// </summary>
public sealed class ScratchRewardOffering
{
    private readonly ScratchCalendar _scratchCalendar;

    public ScratchRewardOffering(ScratchCalendar scratchCalendar)
    {
        _scratchCalendar = scratchCalendar;
    }

    public ScratchReward Offer(
        Guid ownerId,
        Product product,
        IReadOnlyList<ScratchReward> rewardsOfProduct,
        int percent,
        int quantity,
        DateTime utcNow)
    {
        if (product.OwnerId != ownerId || product.Reference.EntityType != ProductType.Tour)
        {
            throw new DomainException("A reward can be offered only on your own tour.");
        }

        if (product.Price == 0)
        {
            throw new DomainException("A reward cannot be offered on a free tour.");
        }

        var scratchDate = _scratchCalendar.NextScratchDate(utcNow);
        if (rewardsOfProduct.Any(reward => reward.WithdrawnOn is null && reward.ScratchDate == scratchDate))
        {
            throw new DomainException("The tour already has a reward for that day.");
        }

        return new ScratchReward(ownerId, product.Id, percent, quantity, scratchDate);
    }
}
