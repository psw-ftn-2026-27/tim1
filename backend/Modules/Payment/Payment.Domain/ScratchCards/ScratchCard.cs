using Shared.Domain;

namespace Payment.Domain.ScratchCards;

/// <summary>
/// A card a user has scratched: which piece of which reward they got and the coupon made for it.
/// A card nobody touched is not recorded, and a recorded one never changes. One card per user and
/// date, and one per piece of a reward, are database guarantees, because no aggregate sees the
/// other cards.
/// </summary>
public sealed class ScratchCard : AggregateRoot
{
    public Guid UserId { get; private set; }
    public DateOnly ScratchDate { get; private set; }
    public Guid RewardId { get; private set; }
    public Guid CouponId { get; private set; }
    public int PieceNumber { get; private set; }
    public DateTime ScratchedAt { get; private set; }

    private ScratchCard() { }

    public ScratchCard(
        Guid userId, DateOnly scratchDate, Guid rewardId, Guid couponId, int pieceNumber, DateTime scratchedAt)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        ScratchDate = scratchDate;
        RewardId = rewardId;
        CouponId = couponId;
        PieceNumber = pieceNumber;
        ScratchedAt = scratchedAt;
    }
}
