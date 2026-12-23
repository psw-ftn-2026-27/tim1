namespace Exploration.Domain.TourReviews;

/// <summary>
/// How a tour is rated across all its reviews. AverageRating is null while the tour has no
/// reviews; RatingCounts holds how many reviews gave each rating, from 1 at index 0 to 5 at index 4.
/// </summary>
public sealed record TourRatingSummary(double? AverageRating, int ReviewCount, IReadOnlyList<int> RatingCounts);
