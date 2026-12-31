using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

public sealed class Tour : AggregateRoot
{
    private const int MinimumDescriptionLengthForPublishing = 100;
    private const int MinimumKeypointsForPublishing = 2;

    private readonly List<TransportTime> _transportTimes = [];
    private readonly List<Keypoint> _keypoints = [];
    private readonly List<Storypoint> _storypoints = [];

    public Guid AuthorId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public TourDifficulty Difficulty { get; private set; }
    public List<string> Tags { get; private set; }
    public TourStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }
    public GroupSize GroupSize { get; private set; }
    public IReadOnlyList<TransportTime> TransportTimes => _transportTimes;
    public IReadOnlyList<Keypoint> Keypoints => _keypoints;
    public IReadOnlyList<Storypoint> Storypoints => _storypoints;
    public double Length { get; private set; }
    public Guid? SourceSurveyId { get; private set; }

    private Tour()
    {
        Name = null!;
        Description = null!;
        Tags = null!;
        GroupSize = null!;
    }

    public Tour(Guid authorId, string name, string description, TourDifficulty difficulty, List<string> tags, GroupSize groupSize, Guid? sourceSurveyId = null)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A tour requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A tour requires a description.");
        }
        if (tags is null || tags.Count == 0)
        {
            throw new DomainException("A tour requires at least one tag.");
        }

        AuthorId = authorId;
        Name = name;
        Description = description;
        Difficulty = difficulty;
        Tags = tags;
        GroupSize = groupSize;
        SourceSurveyId = sourceSurveyId;
        Status = TourStatus.Draft;
    }

    // The times come from measuring the route through the current keypoints, one leg per pair of
    // consecutive keypoints. A new measurement replaces every earlier time.
    public void SetTransportTimes(List<TransportTime> times)
    {
        EnsureNotArchived();
        if (_keypoints.Count < 2)
        {
            throw new DomainException("A tour needs at least two keypoints to get transport times.");
        }
        if (times is null || times.Count == 0)
        {
            throw new DomainException("At least one transport time is required.");
        }
        if (times.DistinctBy(time => time.Transport).Count() != times.Count)
        {
            throw new DomainException("Each transport mode can have only one time.");
        }
        if (times.Any(time => time.LegSeconds?.Count != _keypoints.Count - 1))
        {
            throw new DomainException("A transport time needs exactly one leg between each pair of consecutive keypoints.");
        }

        _transportTimes.Clear();
        _transportTimes.AddRange(times);
    }

    public void AddKeypoint(string name, string description, Guid imageId, string? secret, bool publiclyVisible, Coordinate location)
    {
        EnsureNotArchived();

        _keypoints.Add(new Keypoint(name, description, imageId, secret, publiclyVisible, location));
        _transportTimes.Clear();
    }

    // Returns the id of the image the keypoint no longer uses, or null when it keeps its image.
    public Guid? UpdateKeypoint(Guid keypointId, string name, string description, Guid imageId, string? secret, Coordinate location, bool hasBuyers)
    {
        EnsureNotArchived();

        var keypoint = FindKeypoint(keypointId);
        if (Status == TourStatus.Published && hasBuyers
            && !string.IsNullOrWhiteSpace(keypoint.Secret) && string.IsNullOrWhiteSpace(secret))
        {
            throw new DomainException("The secret of a keypoint of a tour that has buyers cannot be removed.");
        }

        var previousImageId = keypoint.ImageId;
        var moved = keypoint.Location != location;
        keypoint.Update(name, description, imageId, secret, location);
        // Only a moved keypoint changes the route, so only then are the measured times out of date.
        if (moved)
        {
            _transportTimes.Clear();
        }

        return previousImageId == imageId ? null : previousImageId;
    }

    // Whether the author may take away a keypoint, a leg story or a storypoint. Buyers keep all they paid for.
    public bool AllowsRemoval(bool hasBuyers)
    {
        return Status == TourStatus.Draft || (Status == TourStatus.Published && !hasBuyers);
    }

    // Returns the id of the image the removed keypoint used. The story of the leg to the removed
    // keypoint goes with it; the next keypoint gets a new, merged leg, which has no story yet.
    // The storypoints of the removed keypoint go with it too; those of the other keypoints stay as they are.
    public Guid RemoveKeypoint(Guid keypointId, bool hasBuyers)
    {
        EnsureNotArchived();

        var keypoint = FindKeypoint(keypointId);
        if (!AllowsRemoval(hasBuyers))
        {
            throw new DomainException("A keypoint of a tour that has buyers cannot be removed.");
        }
        if (Status == TourStatus.Published && _keypoints.Count <= MinimumKeypointsForPublishing)
        {
            throw new DomainException($"A published tour must keep at least {MinimumKeypointsForPublishing} keypoints.");
        }

        var position = _keypoints.IndexOf(keypoint);
        if (position < _keypoints.Count - 1)
        {
            _keypoints[position + 1].RemoveLegStory();
        }
        _keypoints.Remove(keypoint);
        _storypoints.RemoveAll(storypoint => storypoint.KeypointId == keypointId);
        _transportTimes.Clear();

        return keypoint.ImageId;
    }

    // The length is measured on the map by the client; the domain only checks that it is a sensible number.
    public void SetLength(double lengthKm)
    {
        EnsureNotArchived();
        if (double.IsNaN(lengthKm) || double.IsInfinity(lengthKm) || lengthKm < 0)
        {
            throw new DomainException("A tour length cannot be negative.");
        }

        Length = lengthKm;
    }

    public void SetKeypointVisibility(Guid keypointId, bool publiclyVisible)
    {
        EnsureNotArchived();

        FindKeypoint(keypointId).SetPubliclyVisible(publiclyVisible);
    }

    // The venue belongs to Hospitality, so the keypoint keeps only its id. A new link replaces
    // the previous one, because a keypoint has at most one venue.
    public void LinkKeypointToVenue(Guid keypointId, Guid venueId, bool venueIsPremium)
    {
        EnsureNotArchived();

        var keypoint = FindKeypoint(keypointId);
        if (!venueIsPremium)
        {
            throw new DomainException("A keypoint can be linked only to a venue whose owner has a premium account.");
        }

        keypoint.LinkVenue(venueId);
    }

    public void UnlinkKeypointFromVenue(Guid keypointId)
    {
        EnsureNotArchived();

        FindKeypoint(keypointId).UnlinkVenue();
    }

    // Adds or replaces the story of the leg that leads to the keypoint. Buyers do not prevent it.
    public void SetLegStory(Guid keypointId, string story)
    {
        EnsureNotArchived();

        FindKeypoint(keypointId).SetLegStory(story);
    }

    public void RemoveLegStory(Guid keypointId, bool hasBuyers)
    {
        EnsureNotArchived();

        var keypoint = FindKeypoint(keypointId);
        if (!AllowsRemoval(hasBuyers))
        {
            throw new DomainException("A leg story of a tour that has buyers cannot be removed.");
        }

        keypoint.RemoveLegStory();
    }

    // Buyers do not prevent adding or changing a storypoint, only removing it.
    public void AddStorypoint(Guid keypointId, StorypointKind kind, string name, string story, Coordinate location, int radiusMeters)
    {
        EnsureNotArchived();

        var keypoint = FindKeypoint(keypointId);
        _storypoints.Add(new Storypoint(keypoint.Id, kind, name, story, location, radiusMeters));
    }

    public void UpdateStorypoint(Guid storypointId, Guid keypointId, StorypointKind kind, string name, string story, Coordinate location, int radiusMeters)
    {
        EnsureNotArchived();

        var storypoint = FindStorypoint(storypointId);
        var keypoint = FindKeypoint(keypointId);
        storypoint.Update(keypoint.Id, kind, name, story, location, radiusMeters);
    }

    public void RemoveStorypoint(Guid storypointId, bool hasBuyers)
    {
        EnsureNotArchived();

        var storypoint = FindStorypoint(storypointId);
        if (!AllowsRemoval(hasBuyers))
        {
            throw new DomainException("A storypoint of a tour that has buyers cannot be removed.");
        }

        _storypoints.Remove(storypoint);
    }

    public void Publish(decimal price)
    {
        if (Status != TourStatus.Draft)
        {
            throw new DomainException("Only a draft tour can be published.");
        }
        if (price < 0)
        {
            throw new DomainException("A tour price cannot be negative.");
        }
        
        if (Description.Length < MinimumDescriptionLengthForPublishing)
        {
            throw new DomainException($"A tour can be published only with a description of at least {MinimumDescriptionLengthForPublishing} characters.");
        }
        if (_transportTimes.Count == 0)
        {
            throw new DomainException("A tour can be published only with at least one transport time.");
        }
        if (_keypoints.Count < MinimumKeypointsForPublishing)
        {
            throw new DomainException($"A tour can be published only with at least {MinimumKeypointsForPublishing} keypoints.");
        }

        Status = TourStatus.Published;
        PublishedAt = DateTime.UtcNow;
    }

    public void Archive()
    {
        if (Status != TourStatus.Published)
        {
            throw new DomainException("Only a published tour can be archived.");
        }

        Status = TourStatus.Archived;
        ArchivedAt = DateTime.UtcNow;
    }

    public void Reactivate()
    {
        if (Status != TourStatus.Archived)
        {
            throw new DomainException("Only an archived tour can be reactivated.");
        }

        Status = TourStatus.Published;
        ArchivedAt = null;
    }

    // A draft is visible to its author only, an archived tour to its author and its buyers.
    public bool CanBePreviewedBy(Guid userId, bool hasPurchased)
    {
        return Status switch
        {
            TourStatus.Draft => userId == AuthorId,
            TourStatus.Archived => userId == AuthorId || hasPurchased,
            _ => true
        };
    }

    // The author and the buyers see every keypoint, everyone else only the publicly visible ones.
    // The position is the keypoint's place in the whole tour, counted from 1, not in the returned list.
    public List<VisibleKeypoint> KeypointsVisibleTo(Guid userId, bool hasPurchased)
    {
        var seesAll = userId == AuthorId || hasPurchased;

        return _keypoints
            .Select((keypoint, index) => new VisibleKeypoint(keypoint, index + 1))
            .Where(visible => seesAll || visible.Keypoint.PubliclyVisible)
            .ToList();
    }

    public const int AreaMarginMeters = 300;

    // The center is the average of the keypoints, and the circle reaches the farthest one with a margin.
    public TourArea? GetArea()
    {
        if (_keypoints.Count == 0)
        {
            return null;
        }
        var center = new Coordinate(
            _keypoints.Average(keypoint => keypoint.Location.Latitude),
            _keypoints.Average(keypoint => keypoint.Location.Longitude));
        var farthest = _keypoints.Max(keypoint => center.DistanceTo(keypoint.Location));
        return new TourArea(center, (int)Math.Ceiling(farthest) + AreaMarginMeters);
    }

    public bool CanSeeSecrets(Guid userId)
    {
        return userId == AuthorId;
    }

    private void EnsureNotArchived()
    {
        if (Status == TourStatus.Archived)
        {
            throw new DomainException("An archived tour cannot be changed.");
        }
    }

    private Keypoint FindKeypoint(Guid keypointId)
    {
        var keypoint = _keypoints.FirstOrDefault(candidate => candidate.Id == keypointId);
        if (keypoint is null)
        {
            throw new NotFoundException($"Keypoint {keypointId} does not exist.");
        }
        return keypoint;
    }

    private Storypoint FindStorypoint(Guid storypointId)
    {
        var storypoint = _storypoints.FirstOrDefault(candidate => candidate.Id == storypointId);
        if (storypoint is null)
        {
            throw new NotFoundException($"Storypoint {storypointId} does not exist.");
        }
        return storypoint;
    }
}
