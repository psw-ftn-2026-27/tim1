namespace Exploration.Application.TourReviewing;

// RatingCounts holds how many reviews gave each rating, from 1 at index 0 to 5 at index 4.
public sealed record TourRatingDto(double? AverageRating, int ReviewCount, List<int> RatingCounts);
