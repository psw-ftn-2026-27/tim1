using Exploration.Application.TourReviewing;
using Exploration.Application.TourReviews;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourReviews;

internal sealed class TourReviewReadRepository : ITourReviewReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourReviewReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourReviewDto?> GetByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourReviews
            .Where(review => review.TouristId == touristId && review.TourId == tourId)
            .Select(review => new TourReviewDto(
                review.Id,
                review.TourId,
                review.Rating,
                review.Comment,
                review.ImageIds,
                review.CompletionPercentage,
                review.CreatedAt,
                review.LastModifiedAt))
            .FirstOrDefaultAsync();
    }

    public Task<bool> ShowsImageAsync(Guid reviewId, Guid imageId)
    {
        return _dbContext.TourReviews
            .AnyAsync(review => review.Id == reviewId && review.ImageIds.Contains(imageId));
    }
}
