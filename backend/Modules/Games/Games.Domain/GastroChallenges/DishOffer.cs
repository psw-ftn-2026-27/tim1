using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>The dish a venue offers in a gastro challenge. The price is in dinars and is only shown, never charged.</summary>
public sealed record DishOffer
{
    public string Name { get; private init; }
    public string Description { get; private init; }
    public decimal Price { get; private init; }

    private DishOffer()
    {
        Name = null!;
        Description = null!;
    }

    public DishOffer(string name, string description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Jelo mora da ima naziv.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Jelo mora da ima opis.");
        }
        if (price <= 0)
        {
            throw new DomainException("Cena jela mora da bude veća od nule.");
        }

        Name = name;
        Description = description;
        Price = price;
    }
}
