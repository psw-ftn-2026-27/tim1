using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ScratchRewards;

/// <summary>
/// Discounted pieces of a tour that its author offers as a reward on one scratch day. The reward
/// remembers the exact date, so a later change of the scratch day leaves it where it was.
/// Withdrawing it keeps it recorded, because the author's list shows what has been offered.
/// </summary>
public sealed class ScratchReward : AggregateRoot
{
    public Guid OwnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Percent { get; private set; }
    public int Quantity { get; private set; }
    public int GivenCount { get; private set; }
    public DateOnly ScratchDate { get; private set; }
    public DateOnly? WithdrawnOn { get; private set; }

    private ScratchReward() { }

    public ScratchReward(Guid ownerId, Guid productId, int percent, int quantity, DateOnly scratchDate)
        : base(Guid.NewGuid())
    {
        if (percent < 1 || percent > 100)
        {
            throw new DomainException("The discount of a reward is a whole number from 1 to 100 percent.");
        }

        if (quantity < 1 || quantity > 100)
        {
            throw new DomainException("The number of pieces of a reward is a whole number from 1 to 100.");
        }

        OwnerId = ownerId;
        ProductId = productId;
        Percent = percent;
        Quantity = quantity;
        ScratchDate = scratchDate;
    }

    public void Withdraw(DateOnly today)
    {
        if (StatusOn(today) != ScratchRewardStatus.Scheduled)
        {
            throw new DomainException("Only a reward whose day has not started yet can be withdrawn.");
        }

        WithdrawnOn = today;
    }

    /// <summary>
    /// Gives one piece away and returns its number, from 1 to the quantity. A given piece never
    /// comes back to the author, so nothing lowers the count.
    /// </summary>
    public int Give(DateOnly today)
    {
        if (StatusOn(today) != ScratchRewardStatus.Running)
        {
            throw new DomainException("A reward is given only on its scratch day and only while it is offered.");
        }

        if (GivenCount >= Quantity)
        {
            throw new DomainException("The reward has no pieces left.");
        }

        GivenCount++;
        return GivenCount;
    }

    public ScratchRewardStatus StatusOn(DateOnly today)
    {
        if (WithdrawnOn is not null)
        {
            return ScratchRewardStatus.Withdrawn;
        }

        if (today < ScratchDate)
        {
            return ScratchRewardStatus.Scheduled;
        }

        return today == ScratchDate ? ScratchRewardStatus.Running : ScratchRewardStatus.Finished;
    }
}
