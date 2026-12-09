using Exploration.Application.TourReviewing;

namespace Exploration.Application.TourReviews;

public interface ITourReviewReadRepository
{
    Task<TourReviewDto?> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<bool> ShowsImageAsync(Guid reviewId, Guid imageId);
}
