using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// A place on the tour that has a story but is not a keypoint. It belongs to one keypoint of the
// tour, and stands either next to it or on the way to it.
public sealed class Storypoint : Entity
{
    private const int MinimumRadiusMeters = 20;
    private const int MaximumRadiusMeters = 200;

    public Guid KeypointId { get; private set; }
    public StorypointKind Kind { get; private set; }
    public string Name { get; private set; }
    public string Story { get; private set; }
    public Coordinate Location { get; private set; }
    public int RadiusMeters { get; private set; }

    private Storypoint()
    {
        Name = null!;
        Story = null!;
        Location = null!;
    }

    internal Storypoint(Guid keypointId, StorypointKind kind, string name, string story, Coordinate location, int radiusMeters)
        : base(Guid.NewGuid())
    {
        Validate(kind, name, story, location, radiusMeters);

        KeypointId = keypointId;
        Kind = kind;
        Name = name;
        Story = story;
        Location = location;
        RadiusMeters = radiusMeters;
    }

    internal void Update(Guid keypointId, StorypointKind kind, string name, string story, Coordinate location, int radiusMeters)
    {
        Validate(kind, name, story, location, radiusMeters);

        KeypointId = keypointId;
        Kind = kind;
        Name = name;
        Story = story;
        Location = location;
        RadiusMeters = radiusMeters;
    }

    private static void Validate(StorypointKind kind, string name, string story, Coordinate location, int radiusMeters)
    {
        // The kind can arrive from the client as a number that is not one of the two kinds.
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("A storypoint is either at a keypoint or on the way to it.");
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A storypoint requires a name.");
        }
        if (string.IsNullOrWhiteSpace(story))
        {
            throw new DomainException("A storypoint requires a story.");
        }
        if (location is null)
        {
            throw new DomainException("A storypoint requires a location.");
        }
        if (radiusMeters < MinimumRadiusMeters || radiusMeters > MaximumRadiusMeters)
        {
            throw new DomainException($"The radius of a storypoint must be between {MinimumRadiusMeters} and {MaximumRadiusMeters} meters.");
        }
    }
}
