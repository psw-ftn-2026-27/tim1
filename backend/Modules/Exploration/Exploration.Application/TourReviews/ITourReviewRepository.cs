using Exploration.Domain.TourReviews;

namespace Exploration.Application.TourReviews;

public interface ITourReviewRepository
{
    Task<TourReview?> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    void Add(TourReview review);
}
