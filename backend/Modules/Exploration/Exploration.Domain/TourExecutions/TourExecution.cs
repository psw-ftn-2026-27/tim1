using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

/// <summary>
/// One tourist's walk through one tour. The tour and the tourist are known by ID only; the
/// methods that need the tour's keypoints receive them, in the order the author set.
/// A session is started only through <see cref="TourExecutionStarter"/>.
/// </summary>
public sealed class TourExecution : AggregateRoot
{
    public const double ReachDistanceMeters = 50;

    private readonly List<ReachedKeypoint> _reachedKeypoints = [];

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

    private TourExecution()
    {
        StartPosition = null!;
    }

    internal TourExecution(Guid touristId, Guid tourId, Coordinate startPosition) : base(Guid.NewGuid())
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
    }

    public void CheckPosition(Coordinate position, IReadOnlyList<Keypoint> keypoints)
    {
        EnsureActive();

        var now = DateTime.UtcNow;
        LastActivityAt = now;

        foreach (var keypoint in keypoints)
        {
            if (!IsReached(keypoint.Id) && position.DistanceTo(keypoint.Location) <= ReachDistanceMeters)
            {
                _reachedKeypoints.Add(new ReachedKeypoint(keypoint.Id, now));
            }
        }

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
