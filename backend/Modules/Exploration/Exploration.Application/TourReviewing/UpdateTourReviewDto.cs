namespace Exploration.Application.TourReviewing;

public sealed record UpdateTourReviewDto(int Rating, string Comment, List<Guid> ImageIds);
