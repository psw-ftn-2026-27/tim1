namespace Exploration.Application.TourReviewing;

public sealed record CreateTourReviewDto(Guid TourId, int Rating, string Comment, List<Guid> ImageIds);
