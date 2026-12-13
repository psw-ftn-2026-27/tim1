using Exploration.Domain.TourReviews;

namespace Exploration.Application.TourReviews;

public interface ITourReviewRepository
{
    Task<TourReview?> GetByIdAsync(Guid id);
    Task<TourReview?> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<List<TourReview>> GetByTourAsync(Guid tourId);
    void Add(TourReview review);
}
