using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Promotions;

/// <summary>
/// A lower price an owner offers for one of their products over a stretch of time. The
/// promotion keeps the owner it was made by, so stopping it, reading it and listing an owner's
/// promotions all stay inside one aggregate. Stopping it and letting it run out both leave it
/// recorded, because the owner's list shows what has been offered before.
/// </summary>
public sealed class Promotion : AggregateRoot
{
    public Guid OwnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Percent { get; private set; }
    public PromotionPeriod Period { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    private Promotion()
    {
        Period = null!;
    }

    public Promotion(Guid ownerId, Guid productId, int percent, PromotionPeriod period)
        : this(ownerId, productId, percent, period, DateTime.UtcNow)
    {
    }

    /// <summary>Takes the moment explicitly, so test seeds can describe a promotion made in the past.</summary>
    public Promotion(Guid ownerId, Guid productId, int percent, PromotionPeriod period, DateTime now)
        : base(Guid.NewGuid())
    {
        Validate(percent, period, now);

        OwnerId = ownerId;
        ProductId = productId;
        Percent = percent;
        Period = period;
        CreatedAt = now;
    }

    /// <summary>
    /// Gives the promotion a new discount and a new period, which hold from this moment on. The
    /// product stays as it was, because a promotion is offered on the one product it was made for.
    /// One that is over or stopped cannot be changed: a new period would never apply, and the
    /// owner's list would stop telling what was offered before.
    /// </summary>
    public void Change(int percent, PromotionPeriod period)
    {
        var now = DateTime.UtcNow;
        if (StatusAt(now) is not (PromotionStatus.Scheduled or PromotionStatus.Running))
        {
            throw new DomainException("A promotion that is over or already stopped cannot be changed.");
        }

        Validate(percent, period, now);

        Percent = percent;
        Period = period;
    }

    /// <summary>
    /// Stops the promotion before its period runs out. The promotion is kept instead of deleted,
    /// so the owner still sees it; one that is over or already stopped cannot be stopped again.
    /// </summary>
    public void Cancel(DateTime now)
    {
        if (StatusAt(now) is not (PromotionStatus.Scheduled or PromotionStatus.Running))
        {
            throw new DomainException("A promotion that is over or already stopped cannot be stopped.");
        }

        CancelledAt = now;
    }

    public PromotionStatus StatusAt(DateTime now)
    {
        if (CancelledAt is not null)
        {
            return PromotionStatus.Cancelled;
        }

        if (Period.Contains(now))
        {
            return PromotionStatus.Running;
        }

        return now < Period.StartsAt ? PromotionStatus.Scheduled : PromotionStatus.Past;
    }

    /// <summary>
    /// Whether this promotion shares a moment with the given period, which is how the scheduling
    /// service keeps at most one promotion over a product at any moment.
    /// </summary>
    public bool Overlaps(PromotionPeriod period)
    {
        return Period.Overlaps(period);
    }

    private static void Validate(int percent, PromotionPeriod period, DateTime now)
    {
        if (percent < 1 || percent > 100)
        {
            throw new DomainException("The discount of a promotion is a whole number from 1 to 100 percent.");
        }

        if (period.EndsAt <= now)
        {
            throw new DomainException("A promotion must end in the future.");
        }
    }
}
