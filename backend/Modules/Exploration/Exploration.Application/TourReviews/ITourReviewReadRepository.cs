using Exploration.Application.TourReviewing;
using Shared.Domain;

namespace Exploration.Application.TourReviews;

public interface ITourReviewReadRepository
{
    Task<TourReviewDto?> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<bool> ShowsImageAsync(Guid reviewId, Guid imageId);
    /// <summary>Returns the basic facts of a tour tourists can see (not a draft), or null when there is none.</summary>
    Task<ReviewedTourDto?> GetReviewedTourAsync(Guid tourId);
    Task<PageResult<TourReviewListItemDto>> GetByTourAsync(Guid tourId, TourReviewSortOrder sort, int page, int pageSize);
}
