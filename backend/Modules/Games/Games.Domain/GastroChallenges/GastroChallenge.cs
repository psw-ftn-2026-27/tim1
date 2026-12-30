using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>
/// A dish that players look for in a city. It is published the moment it is created and never
/// changes afterwards; whether it is still ongoing follows from its period, so no status is stored.
/// </summary>
public sealed class GastroChallenge : AggregateRoot
{
    public string Name { get; private set; }
    public string Dish { get; private set; }
    public string City { get; private set; }
    public ChallengeArea Area { get; private set; }
    public ChallengePeriod Period { get; private set; }

    private GastroChallenge()
    {
        Name = null!;
        Dish = null!;
        City = null!;
        Area = null!;
        Period = null!;
    }

    public GastroChallenge(string name, string dish, string city, ChallengeArea area, ChallengePeriod period)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Izazov mora da ima naziv.");
        }
        if (string.IsNullOrWhiteSpace(dish))
        {
            throw new DomainException("Izazov mora da ima jelo.");
        }
        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainException("Izazov mora da ima grad.");
        }

        Name = name;
        Dish = dish;
        City = city;
        Area = area;
        Period = period;
    }

    public bool IsOngoingAt(DateTime now)
    {
        return Period.Contains(now);
    }
}
