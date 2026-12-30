using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>The time a gastro challenge lasts, in UTC: from its publication up to, but not including, its end.</summary>
public sealed record ChallengePeriod
{
    public const int MinDurationHours = 24;

    public DateTime StartsAt { get; private init; }
    public DateTime EndsAt { get; private init; }

    private ChallengePeriod() { }

    public ChallengePeriod(DateTime startsAt, DateTime endsAt)
    {
        if (endsAt - startsAt < TimeSpan.FromHours(MinDurationHours))
        {
            throw new DomainException($"Izazov mora da traje najmanje {MinDurationHours} sata.");
        }

        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public bool Contains(DateTime now)
    {
        return now >= StartsAt && now < EndsAt;
    }
}
