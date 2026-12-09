using Shared.Domain.Exceptions;

namespace Payment.Domain.Promotions;

/// <summary>
/// The stretch of time a promotion runs for. Both ends belong to it, so a promotion applies
/// on the very moment it starts and on the very moment it ends.
/// </summary>
public sealed record PromotionPeriod
{
    public DateTime StartsAt { get; private init; }
    public DateTime EndsAt { get; private init; }

    private PromotionPeriod() { }

    public PromotionPeriod(DateTime startsAt, DateTime endsAt)
    {
        if (endsAt <= startsAt)
        {
            throw new DomainException("A promotion must end after it starts.");
        }

        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public bool Contains(DateTime moment)
    {
        return moment >= StartsAt && moment <= EndsAt;
    }

    /// <summary>Whether the two periods share at least one moment, the ends counting as shared.</summary>
    public bool Overlaps(PromotionPeriod other)
    {
        return StartsAt <= other.EndsAt && other.StartsAt <= EndsAt;
    }
}
