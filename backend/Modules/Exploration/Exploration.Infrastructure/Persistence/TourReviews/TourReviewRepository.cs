using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourReviews;

internal sealed class TourReviewRepository : ITourReviewRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourReviewRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourReview?> GetByIdAsync(Guid id)
    {
        return _dbContext.TourReviews.FirstOrDefaultAsync(review => review.Id == id);
    }

    public Task<TourReview?> GetByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourReviews
            .FirstOrDefaultAsync(review => review.TouristId == touristId && review.TourId == tourId);
    }

    public Task<List<TourReview>> GetByTourAsync(Guid tourId)
    {
        return _dbContext.TourReviews.Where(review => review.TourId == tourId).ToListAsync();
    }

    public void Add(TourReview review)
    {
        _dbContext.TourReviews.Add(review);
    }
}
