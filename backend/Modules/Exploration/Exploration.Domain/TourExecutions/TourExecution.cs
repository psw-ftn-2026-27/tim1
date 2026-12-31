using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

/// <summary>
/// One tourist's walk through one tour. The tour and the tourist are known by ID only; the
/// methods that need the tour's keypoints receive them, in the order the author set, and those
/// that need its storypoints receive them too. Stories are remembered by ID, never by text, so
/// the tourist always reads the current one.
/// A session is started only through <see cref="TourExecutionStarter"/>.
/// </summary>
public sealed class TourExecution : AggregateRoot
{
    public const double ReachDistanceMeters = 50;

    private readonly List<ReachedKeypoint> _reachedKeypoints = [];
    private readonly List<RecordedLegStory> _recordedLegStories = [];
    private readonly List<DiscoveredStorypoint> _discoveredStorypoints = [];

    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public Coordinate StartPosition { get; private set; }
    public TourExecutionStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime LastActivityAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public int? RequiredKeypointCountAtCompletion { get; private set; }
    // The share of the tour's keypoints reached, from 0 to 100, as of the last position check.
    public double CompletionPercentage { get; private set; }
    public IReadOnlyList<ReachedKeypoint> ReachedKeypoints => _reachedKeypoints;
    public IReadOnlyList<RecordedLegStory> RecordedLegStories => _recordedLegStories;
    // In the order of discovery. All discoveries of one position check have the same time, so the
    // order comes from the list, not from the time.
    public IReadOnlyList<DiscoveredStorypoint> DiscoveredStorypoints => _discoveredStorypoints;

    private TourExecution()
    {
        StartPosition = null!;
    }

    internal TourExecution(Guid touristId, Guid tourId, Coordinate startPosition, IReadOnlyList<Keypoint> keypoints) : base(Guid.NewGuid())
    {
        if (startPosition is null)
        {
            throw new DomainException("A tour execution requires a start position.");
        }

        TouristId = touristId;
        TourId = tourId;
        StartPosition = startPosition;
        Status = TourExecutionStatus.Active;
        StartedAt = DateTime.UtcNow;
        LastActivityAt = StartedAt;
        RecordOpenLegStories(keypoints, StartedAt);
    }

    // The order matters: a keypoint reached in this check opens the next leg and its storypoints,
    // so their stories can be recorded and discovered in the same check.
    public void CheckPosition(Coordinate position, IReadOnlyList<Keypoint> keypoints, IReadOnlyList<Storypoint> storypoints)
    {
        EnsureActive();

        var now = DateTime.UtcNow;
        LastActivityAt = now;

        ReachNextKeypoints(position, keypoints, now);
        RecordOpenLegStories(keypoints, now);
        DiscoverStorypoints(position, keypoints, storypoints, now);
        UpdateCompletionPercentage(keypoints);
    }

    public Keypoint? NextKeypoint(IReadOnlyList<Keypoint> keypoints)
    {
        return keypoints.FirstOrDefault(keypoint => !IsReached(keypoint.Id));
    }

    public bool CanSeeSecret(Guid keypointId)
    {
        return IsReached(keypointId);
    }

    // A discovered storypoint stays visible for good, even after the author moves it to another keypoint.
    public bool CanSeeStorypoint(Storypoint storypoint, IReadOnlyList<Keypoint> keypoints)
    {
        if (HasDiscovered(storypoint.Id))
        {
            return true;
        }
        if (Status != TourExecutionStatus.Active)
        {
            return false;
        }

        return storypoint.Kind == StorypointKind.AtKeypoint
            ? IsReached(storypoint.KeypointId)
            : IsLegOpen(storypoint.KeypointId, keypoints);
    }

    public bool HasDiscovered(Guid storypointId)
    {
        return _discoveredStorypoints.Any(discovered => discovered.StorypointId == storypointId);
    }

    // The keypoint is the one the leg leads to.
    public bool CanReadLegStory(Guid keypointId)
    {
        return _recordedLegStories.Any(recorded => recorded.KeypointId == keypointId);
    }

    // The stories of an active session are still being recorded, so it has no collection yet.
    public bool HasStoryCollection()
    {
        return Status is TourExecutionStatus.Completed or TourExecutionStatus.Abandoned;
    }

    public void Complete(IReadOnlyList<Keypoint> keypoints, DateTime? completedAt = null)
    {
        EnsureActive();
        if (keypoints.Any(keypoint => !IsReached(keypoint.Id)))
        {
            throw new DomainException("A tour can be completed only after all its keypoints are reached.");
        }

        Status = TourExecutionStatus.Completed;
        EndedAt = completedAt ?? DateTime.UtcNow;
        RequiredKeypointCountAtCompletion = keypoints.Count;
    }

    public void Abandon()
    {
        EnsureActive();

        Status = TourExecutionStatus.Abandoned;
        EndedAt = DateTime.UtcNow;
    }

    // Keypoints count only in the author's order, because the tourist is led to one at a time and
    // must not pass a later one unknowingly. Neighbours that are close together can count in the same check.
    private void ReachNextKeypoints(Coordinate position, IReadOnlyList<Keypoint> keypoints, DateTime now)
    {
        var next = NextKeypoint(keypoints);
        while (next is not null && position.DistanceTo(next.Location) <= ReachDistanceMeters)
        {
            _reachedKeypoints.Add(new ReachedKeypoint(next.Id, now));
            next = NextKeypoint(keypoints);
        }
    }

    private void RecordOpenLegStories(IReadOnlyList<Keypoint> keypoints, DateTime now)
    {
        foreach (var keypoint in keypoints)
        {
            if (keypoint.LegStory is not null && !CanReadLegStory(keypoint.Id) && IsLegOpen(keypoint.Id, keypoints))
            {
                _recordedLegStories.Add(new RecordedLegStory(keypoint.Id, now));
            }
        }
    }

    // The nearest one first, because the tourist reads them in the order of the list.
    private void DiscoverStorypoints(Coordinate position, IReadOnlyList<Keypoint> keypoints, IReadOnlyList<Storypoint> storypoints, DateTime now)
    {
        var inRange = storypoints
            .Where(storypoint => !HasDiscovered(storypoint.Id)
                && CanSeeStorypoint(storypoint, keypoints)
                && position.DistanceTo(storypoint.Location) <= storypoint.RadiusMeters)
            .OrderBy(storypoint => position.DistanceTo(storypoint.Location))
            .ToList();

        foreach (var storypoint in inRange)
        {
            _discoveredStorypoints.Add(new DiscoveredStorypoint(storypoint.Id, now));
        }
    }

    // The leg to the first keypoint is open from the start, every other one once the keypoint
    // before it is reached.
    private bool IsLegOpen(Guid keypointId, IReadOnlyList<Keypoint> keypoints)
    {
        for (var index = 0; index < keypoints.Count; index++)
        {
            if (keypoints[index].Id == keypointId)
            {
                return index == 0 || IsReached(keypoints[index - 1].Id);
            }
        }
        return false;
    }

    // Counted against the tour's current keypoints, so a keypoint the author removed no longer counts.
    private void UpdateCompletionPercentage(IReadOnlyList<Keypoint> keypoints)
    {
        if (keypoints.Count == 0)
        {
            CompletionPercentage = 0;
            return;
        }

        var reachedCount = keypoints.Count(keypoint => IsReached(keypoint.Id));
        CompletionPercentage = 100.0 * reachedCount / keypoints.Count;
    }

    private bool IsReached(Guid keypointId)
    {
        return _reachedKeypoints.Any(reached => reached.KeypointId == keypointId);
    }

    private void EnsureActive()
    {
        if (Status != TourExecutionStatus.Active)
        {
            throw new DomainException("The tour execution has already ended.");
        }
    }
}
