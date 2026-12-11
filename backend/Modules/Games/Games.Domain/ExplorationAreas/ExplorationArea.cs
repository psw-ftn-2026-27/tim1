using Games.Domain.PlayerExplorations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// A circle on the map that players explore. Its challenges are the published challenges inside
/// the circle, so the area stores none of them. A draft can be changed; a published area is
/// visible to players; archiving locks its leaderboard.
/// </summary>
public sealed class ExplorationArea : AggregateRoot
{
    public const int MinChallengeCount = 3;

    public string Name { get; private set; }
    public string Description { get; private set; }
    public AreaBoundary Boundary { get; private set; }
    public ExplorationAreaStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    private ExplorationArea()
    {
        Name = null!;
        Description = null!;
        Boundary = null!;
    }

    public ExplorationArea(string name, string description, AreaBoundary boundary)
        : base(Guid.NewGuid())
    {
        Name = null!;
        Description = null!;
        Boundary = null!;
        SetDetails(name, description, boundary);
        Status = ExplorationAreaStatus.Draft;
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(string name, string description, AreaBoundary boundary)
    {
        if (Status != ExplorationAreaStatus.Draft)
        {
            throw new DomainException("Only a draft area can be changed.");
        }

        SetDetails(name, description, boundary);
    }

    /// <summary>
    /// Publishes the draft when at least three of the published challenges lie inside its circle
    /// and the circle overlaps none of the published areas.
    /// </summary>
    public void Publish(IEnumerable<ExplorableChallenge> publishedChallenges, IEnumerable<AreaBoundary> publishedAreaBoundaries)
    {
        if (Status != ExplorationAreaStatus.Draft)
        {
            throw new DomainException("Only a draft area can be published.");
        }
        if (publishedChallenges.Count(challenge => Boundary.Contains(challenge.Location)) < MinChallengeCount)
        {
            throw new DomainException($"An area needs at least {MinChallengeCount} published challenges inside its circle.");
        }
        if (publishedAreaBoundaries.Any(Boundary.Overlaps))
        {
            throw new DomainException("An area cannot overlap a published area.");
        }

        Status = ExplorationAreaStatus.Published;
    }

    /// <summary>Archives a published area. Its leaderboard then counts only what was solved before this moment.</summary>
    public void Archive(DateTime archivedAt)
    {
        if (Status != ExplorationAreaStatus.Published)
        {
            throw new DomainException("Only a published area can be archived.");
        }

        Status = ExplorationAreaStatus.Archived;
        ArchivedAt = archivedAt;
    }

    public void Delete()
    {
        if (Status is not (ExplorationAreaStatus.Draft or ExplorationAreaStatus.Archived))
        {
            throw new DomainException("Only a draft or archived area can be deleted.");
        }
    }

    private void SetDetails(string name, string description, AreaBoundary boundary)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("An area requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("An area requires a description.");
        }

        Name = name;
        Description = description;
        Boundary = boundary;
    }
}
