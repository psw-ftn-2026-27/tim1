using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourExecutions;

/// <summary>
/// Starts a tourist's session of a tour. The rules span the tourist's other sessions of the
/// same tour, so they live here and not in one session: only a bought tour can be started,
/// and a tourist has at most one active session of it. Ended sessions do not stand in the way.
/// </summary>
public sealed class TourExecutionStarter
{
    public TourExecution Start(
        Guid touristId,
        Guid tourId,
        Coordinate startPosition,
        bool purchased,
        IReadOnlyList<TourExecution> existingExecutions,
        IReadOnlyList<Keypoint> keypoints)
    {
        if (!purchased)
        {
            throw new DomainException("Only a purchased tour can be started.");
        }
        if (existingExecutions.Any(execution =>
                execution.TouristId == touristId
                && execution.TourId == tourId
                && execution.Status == TourExecutionStatus.Active))
        {
            throw new DomainException("The tour already has an active session; continue it instead.");
        }

        return new TourExecution(touristId, tourId, startPosition, keypoints);
    }
}
