using Exploration.Domain.TourExecutions;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

/// <summary>
/// Writes a tourist's review of a tour. The rules span the tourist's purchase, their sessions
/// of the tour and their earlier review, so they live here and not in one review: only a
/// bought tour can be reviewed, more than <see cref="MinimumCompletionPercentage"/> of it must
/// have been walked, the last session must have been active within <see cref="ReviewWindow"/>,
/// and a tourist reviews a tour at most once.
/// </summary>
public sealed class TourReviewWriter
{
    public const double MinimumCompletionPercentage = 35;
    public static readonly TimeSpan ReviewWindow = TimeSpan.FromDays(7);

    // The tourist and the tour are taken from the sessions, since a review is earned by walking the tour.
    public TourReview Write(
        int rating,
        string comment,
        bool purchased,
        IReadOnlyList<TourExecution> executions,
        TourReview? existingReview,
        DateTime now)
    {
        if (!purchased)
        {
            throw new DomainException("Only a purchased tour can be reviewed.");
        }
        if (executions.Count == 0)
        {
            throw new DomainException("A tour can be reviewed only after it has been walked.");
        }
        if (existingReview is not null)
        {
            throw new DomainException("The tour has already been reviewed; change the existing review instead.");
        }

        var completionPercentage = executions.Max(execution => execution.CompletionPercentage);
        if (completionPercentage <= MinimumCompletionPercentage)
        {
            throw new DomainException($"A tour can be reviewed only after more than {MinimumCompletionPercentage}% of it has been walked.");
        }

        var lastExecution = executions.MaxBy(execution => execution.StartedAt)!;
        if (now - lastExecution.LastActivityAt > ReviewWindow)
        {
            throw new DomainException($"A tour can be reviewed only within {ReviewWindow.Days} days of the last activity on it.");
        }

        return new TourReview(lastExecution.TouristId, lastExecution.TourId, rating, comment, completionPercentage, now);
    }
}
