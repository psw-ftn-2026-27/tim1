using Games.Domain.PlayerExplorations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ExplorationAreas;

/// <summary>
/// A circle on the map that players explore. While it is a draft or published, its challenges are
/// the published challenges inside the circle, so the area stores none of them. Archiving keeps the
/// challenges inside the circle at that moment, which locks the leaderboard: challenges published
/// or retired later no longer change it. A draft can be changed; a published area is visible to players.
/// </summary>
public sealed class ExplorationArea : AggregateRoot
{
    public const int MinChallengeCount = 3;

    private readonly List<Guid> _archivedChallengeIds = [];

    public string Name { get; private set; }
    public string Description { get; private set; }
    public AreaBoundary Boundary { get; private set; }
    public ExplorationAreaStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    /// <summary>The challenges inside the circle when the area was archived; empty until then.</summary>
    public IReadOnlyList<Guid> ArchivedChallengeIds => _archivedChallengeIds.AsReadOnly();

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

    /// <summary>
    /// Archives a published area and keeps the published challenges inside its circle at this moment.
    /// Its leaderboard then counts only those challenges, and only what was solved before this moment.
    /// </summary>
    public void Archive(IEnumerable<ExplorableChallenge> publishedChallenges, DateTime archivedAt)
    {
        if (Status != ExplorationAreaStatus.Published)
        {
            throw new DomainException("Only a published area can be archived.");
        }

        Status = ExplorationAreaStatus.Archived;
        ArchivedAt = archivedAt;
        _archivedChallengeIds.AddRange(publishedChallenges
            .Where(challenge => Boundary.Contains(challenge.Location))
            .Select(challenge => challenge.Id)
            .Distinct());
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
