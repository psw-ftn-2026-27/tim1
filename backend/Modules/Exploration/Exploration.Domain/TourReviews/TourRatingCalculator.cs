using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

/// <summary>
/// Sums up how a tour is rated from all its reviews: the average rating, the number of reviews
/// and how many reviews gave each rating from <see cref="TourReviewContent.MinimumRating"/> to
/// <see cref="TourReviewContent.MaximumRating"/>. The answer spans many reviews, so it lives here
/// and not in one review.
/// </summary>
public sealed class TourRatingCalculator
{
    public TourRatingSummary Summarize(Guid tourId, IReadOnlyList<TourReview> reviews)
    {
        if (reviews.Any(review => review.TourId != tourId))
        {
            throw new DomainException("A rating summary is made only from the reviews of one tour.");
        }

        var ratingCounts = Enumerable
            .Range(TourReviewContent.MinimumRating, TourReviewContent.MaximumRating - TourReviewContent.MinimumRating + 1)
            .Select(rating => reviews.Count(review => review.Rating == rating))
            .ToList();
        double? averageRating = reviews.Count == 0 ? null : reviews.Average(review => review.Rating);

        return new TourRatingSummary(averageRating, reviews.Count, ratingCounts);
    }
}
