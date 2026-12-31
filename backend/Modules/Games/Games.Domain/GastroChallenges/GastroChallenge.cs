using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>
/// A dish that players look for in a city. It is published the moment it is created and its details
/// never change afterwards; whether it is still ongoing follows from its period, so no status is
/// stored. While it is ongoing, venues enter it with the dish they offer, each venue once, and
/// explorers taste those dishes.
/// </summary>
public sealed class GastroChallenge : AggregateRoot
{
    public const int MaxTastingDistanceMeters = 50;

    private readonly List<ChallengeEntry> _entries = [];

    public string Name { get; private set; }
    public string Dish { get; private set; }
    public string City { get; private set; }
    public ChallengeArea Area { get; private set; }
    public ChallengePeriod Period { get; private set; }
    public IReadOnlyList<ChallengeEntry> Entries => _entries.AsReadOnly();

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

    /// <summary>Returns why the venue cannot enter the challenge, or null when it can.</summary>
    public EntryObstacle? FindEntryObstacle(Guid venueId, Location location, DateTime now)
    {
        if (_entries.Any(entry => entry.VenueId == venueId))
        {
            return EntryObstacle.AlreadyEntered;
        }
        if (!IsOngoingAt(now))
        {
            return EntryObstacle.Ended;
        }
        if (!Area.Contains(location))
        {
            return EntryObstacle.OutsideArea;
        }

        return null;
    }

    public void Enter(Guid ownerId, Guid venueId, Location location, DishOffer dish, Guid imageId, DateTime now)
    {
        var obstacle = FindEntryObstacle(venueId, location, now);
        if (obstacle is not null)
        {
            throw new DomainException(Describe(obstacle.Value));
        }

        _entries.Add(new ChallengeEntry(ownerId, venueId, dish, imageId));
    }

    public void ChangeEntry(Guid ownerId, DishOffer dish, Guid imageId, bool hasTasting, DateTime now)
    {
        var entry = GetChangeableEntry(ownerId, hasTasting, now);

        entry.Change(dish, imageId);
    }

    public void WithdrawEntry(Guid ownerId, bool hasTasting, DateTime now)
    {
        var entry = GetChangeableEntry(ownerId, hasTasting, now);

        _entries.Remove(entry);
    }

    public ChallengeEntry GetEntry(Guid entryId)
    {
        var entry = _entries.SingleOrDefault(entry => entry.Id == entryId);
        if (entry is null)
        {
            throw new NotFoundException("Objekat nije prijavljen u ovaj izazov.");
        }

        return entry;
    }

    /// <summary>
    /// Allows a tasting only while the challenge is ongoing, for a venue that has entered it, and at
    /// most 50 m from the venue. The distance in the message is rounded up, so it never reads as allowed.
    /// </summary>
    public void EnsureCanTaste(Guid entryId, Location position, Location venueLocation, DateTime now)
    {
        EnsureOngoing(now);
        GetEntry(entryId);

        var distance = position.DistanceTo(venueLocation);
        if (distance > MaxTastingDistanceMeters)
        {
            throw new DomainException(
                $"Udaljen/a si {Math.Ceiling(distance)} m. Priđi na najviše {MaxTastingDistanceMeters} m.");
        }
    }

    public void EnsureOngoing(DateTime now)
    {
        if (!IsOngoingAt(now))
        {
            throw new DomainException("Izazov je završen.");
        }
    }

    private ChallengeEntry GetChangeableEntry(Guid ownerId, bool hasTasting, DateTime now)
    {
        var entry = _entries.SingleOrDefault(entry => entry.OwnerId == ownerId);
        if (entry is null)
        {
            throw new NotFoundException("Tvoj objekat nije prijavljen u ovaj izazov.");
        }
        if (!IsOngoingAt(now))
        {
            throw new DomainException("Izazov je završen, pa prijava više ne može da se menja.");
        }
        if (hasTasting)
        {
            throw new DomainException("Tvoje jelo je već probano, pa prijava više ne može da se menja.");
        }

        return entry;
    }

    private static string Describe(EntryObstacle obstacle)
    {
        return obstacle switch
        {
            EntryObstacle.AlreadyEntered => "Tvoj objekat je već prijavljen u ovaj izazov.",
            EntryObstacle.Ended => "Izazov je završen.",
            _ => "Tvoj objekat nije u području ovog izazova."
        };
    }
}
