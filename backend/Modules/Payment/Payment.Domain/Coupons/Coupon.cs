using System.Security.Cryptography;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Coupons;

/// <summary>
/// A discount a product owner hands out. It is tied to one product of the owner, or to any of
/// them when no product is named. The code is generated here, so a coupon cannot exist without
/// one; that the code is unique is the database guarantee, because no aggregate sees the others.
/// </summary>
public sealed class Coupon : AggregateRoot
{
    public const int CodeLength = 8;
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public Guid OwnerId { get; private set; }
    public Guid? ProductId { get; private set; }
    public int Percent { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string Code { get; private set; }
    public DateTime? UsedAt { get; private set; }

    /// <summary>The only user who may spend the coupon; empty when whoever has the code may.</summary>
    public Guid? RecipientId { get; private set; }

    private Coupon()
    {
        Code = null!;
    }

    public Coupon(Guid ownerId, Guid? productId, int percent, DateTime expiresAt, Guid? recipientId = null)
        : base(Guid.NewGuid())
    {
        if (percent < 1 || percent > 100)
        {
            throw new DomainException("The discount of a coupon is a whole number from 1 to 100 percent.");
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            throw new DomainException("A coupon must expire in the future.");
        }

        OwnerId = ownerId;
        ProductId = productId;
        Percent = percent;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt;
        Code = RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);
        RecipientId = recipientId;
    }

    /// <summary>
    /// Spends the coupon. A coupon that was used or has expired is refused, so it buys at most once.
    /// The moment is a parameter, the way <see cref="StatusAt"/> takes it, so expiry can be tested.
    /// </summary>
    public void Use(DateTime now)
    {
        EnsureValidAt(now);

        UsedAt = now;
    }

    /// <summary>Refuses a buyer the coupon was not made for, and a coupon that is not valid.</summary>
    public void EnsureUsableBy(Guid buyerId, DateTime now)
    {
        if (RecipientId is not null && RecipientId != buyerId)
        {
            throw new DomainException("The coupon belongs to another user.");
        }

        EnsureValidAt(now);
    }

    /// <summary>Refuses a coupon that is used or has expired, without spending it.</summary>
    public void EnsureValidAt(DateTime now)
    {
        if (StatusAt(now) != CouponStatus.Valid)
        {
            throw new DomainException("The coupon is not valid: it is already used or has expired.");
        }
    }

    public CouponStatus StatusAt(DateTime now)
    {
        if (UsedAt is not null)
        {
            return CouponStatus.Used;
        }

        return now > ExpiresAt ? CouponStatus.Expired : CouponStatus.Valid;
    }
}
