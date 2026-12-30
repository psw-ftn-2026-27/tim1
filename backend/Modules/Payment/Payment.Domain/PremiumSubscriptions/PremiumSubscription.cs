using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PremiumSubscriptions;

/// <summary>
/// The premium account of one venue owner. It comes into being when the owner starts the free
/// trial or pays for a month, so an owner without one has a free account and may still start a
/// trial. Both dates stay recorded after they pass, because they show that the owner no longer
/// has the right to a trial.
/// </summary>
public sealed class PremiumSubscription : AggregateRoot
{
    /// <summary>The price of one month of premium in EC, the same for every venue owner.</summary>
    public const decimal MonthlyPrice = 30m;

    private const int DaysOfExpiryWarning = 7;

    public Guid OwnerId { get; private set; }
    public DateTime? TrialEndsAt { get; private set; }
    public DateTime? PaidUntil { get; private set; }

    /// <summary>
    /// When premium ends or has ended, <c>null</c> when it never began. A paid month is added to
    /// the end of a running trial, so the paid date is never before the end of the trial.
    /// </summary>
    public DateTime? ExpiresAt => PaidUntil ?? TrialEndsAt;

    private PremiumSubscription() { }

    public PremiumSubscription(Guid ownerId) : base(Guid.NewGuid())
    {
        OwnerId = ownerId;
    }

    public bool CanStartTrial()
    {
        return TrialEndsAt is null && PaidUntil is null;
    }

    public void StartTrial(DateTime now)
    {
        if (!CanStartTrial())
        {
            throw new DomainException("The free trial is only for owners who have never started one or paid for premium.");
        }

        TrialEndsAt = now.AddMonths(1);
    }

    /// <summary>Adds one calendar month to the end of premium, or to now when premium is not running.</summary>
    public void AddPaidMonth(DateTime now)
    {
        var start = IsPremiumAt(now) ? ExpiresAt!.Value : now;
        PaidUntil = start.AddMonths(1);
    }

    /// <summary>Whether the owner is premium at the given moment. The moment it expires still counts.</summary>
    public bool IsPremiumAt(DateTime now)
    {
        return now <= ExpiresAt;
    }

    /// <summary>Whether the owner is still premium, but for seven days or less.</summary>
    public bool IsExpiringSoonAt(DateTime now)
    {
        return IsPremiumAt(now) && ExpiresAt <= now.AddDays(DaysOfExpiryWarning);
    }
}
