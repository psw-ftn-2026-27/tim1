using Games.Domain.LocationChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.FoodPlaces;

/// <summary>
/// A place to eat, described by the one dish it is known for. An administrator enters it once
/// and games use it from then on, so its owner has nothing to maintain.
/// </summary>
public sealed class FoodPlace : AggregateRoot
{
    public const int MinLabelCount = 2;
    public const int MaxLabelCount = 3;

    private readonly List<DishLabel> _labels = [];

    public string Name { get; private set; }
    public Location Location { get; private set; }
    public KitchenKind Kind { get; private set; }
    public string DishName { get; private set; }
    public string DishDescription { get; private set; }
    public Guid PhotoId { get; private set; }
    public IReadOnlyList<DishLabel> Labels => _labels.AsReadOnly();

    private FoodPlace()
    {
        Name = null!;
        Location = null!;
        DishName = null!;
        DishDescription = null!;
    }

    public FoodPlace(string name, Location location, KitchenKind kind, string dishName, string dishDescription,
        IReadOnlyList<DishLabel> labels, Guid photoId)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A food place requires a name.");
        }
        if (string.IsNullOrWhiteSpace(dishName) || string.IsNullOrWhiteSpace(dishDescription))
        {
            throw new DomainException("A food place requires the name and the description of its dish.");
        }
        if (labels.Distinct().Count() != labels.Count)
        {
            throw new DomainException("A dish cannot have the same label twice.");
        }
        if (labels.Count is < MinLabelCount or > MaxLabelCount)
        {
            throw new DomainException($"A dish requires {MinLabelCount} to {MaxLabelCount} labels.");
        }
        if (photoId == Guid.Empty)
        {
            throw new DomainException("A food place requires a photo of its dish.");
        }

        Name = name;
        Location = location;
        Kind = kind;
        DishName = dishName;
        DishDescription = dishDescription;
        PhotoId = photoId;
        _labels.AddRange(labels);
    }
}
