using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PremiumSubscriptions;

/// <summary>
/// The premium account of one venue owner. It comes into being when the owner starts the free
/// trial, so an owner without one has a free account and may still start a trial. The end of
/// the trial stays recorded after it passes, because it shows that the trial has been used.
/// </summary>
public sealed class PremiumSubscription : AggregateRoot
{
    /// <summary>The price of one month of premium in EC, the same for every venue owner.</summary>
    public const decimal MonthlyPrice = 30m;

    public Guid OwnerId { get; private set; }
    public DateTime? TrialEndsAt { get; private set; }

    private PremiumSubscription() { }

    public PremiumSubscription(Guid ownerId) : base(Guid.NewGuid())
    {
        OwnerId = ownerId;
    }

    public bool CanStartTrial()
    {
        return TrialEndsAt is null;
    }

    public void StartTrial(DateTime now)
    {
        if (!CanStartTrial())
        {
            throw new DomainException("The free trial of premium has already been used.");
        }

        TrialEndsAt = now.AddMonths(1);
    }

    /// <summary>Whether the owner is premium at the given moment. The end of the trial still counts.</summary>
    public bool IsPremiumAt(DateTime now)
    {
        return now <= TrialEndsAt;
    }
}
