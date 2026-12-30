using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.GastroChallenges;

/// <summary>
/// A venue's participation in a gastro challenge with one dish and its photo. Only the ID of the
/// venue is kept; its name, address and location belong to Hospitality.
/// </summary>
public sealed class ChallengeEntry : Entity
{
    public Guid OwnerId { get; private set; }
    public Guid VenueId { get; private set; }
    public DishOffer Dish { get; private set; }
    public Guid ImageId { get; private set; }

    private ChallengeEntry()
    {
        Dish = null!;
    }

    internal ChallengeEntry(Guid ownerId, Guid venueId, DishOffer dish, Guid imageId)
        : base(Guid.NewGuid())
    {
        EnsureHasImage(imageId);

        OwnerId = ownerId;
        VenueId = venueId;
        Dish = dish;
        ImageId = imageId;
    }

    internal void Change(DishOffer dish, Guid imageId)
    {
        EnsureHasImage(imageId);

        Dish = dish;
        ImageId = imageId;
    }

    private static void EnsureHasImage(Guid imageId)
    {
        if (imageId == Guid.Empty)
        {
            throw new DomainException("Prijava mora da ima sliku jela.");
        }
    }
}
