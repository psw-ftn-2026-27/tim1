using Exploration.Application.TourReviewing;
using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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

    public Task<ReviewedTourDto?> GetReviewedTourAsync(Guid tourId)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.Status != TourStatus.Draft)
            .Select(tour => new ReviewedTourDto(
                tour.Id,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Length))
            .FirstOrDefaultAsync();
    }

    public async Task<PageResult<TourReviewListItemDto>> GetByTourAsync(Guid tourId, TourReviewSortOrder sort, int page, int pageSize)
    {
        var reviews = _dbContext.TourReviews.Where(review => review.TourId == tourId);
        var totalCount = await reviews.CountAsync();

        var items = await Sort(reviews, sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(review => new TourReviewListItemDto(
                review.Id,
                review.TouristId,
                "",
                review.Rating,
                review.Comment,
                review.ImageIds,
                review.CompletionPercentage,
                review.CreatedAt,
                review.LastModifiedAt))
            .ToListAsync();
        return new PageResult<TourReviewListItemDto>(items, totalCount);
    }

    // Reviews with the same rating keep the newest first, so a page never reshuffles between visits.
    private static IQueryable<TourReview> Sort(IQueryable<TourReview> reviews, TourReviewSortOrder sort)
    {
        return sort switch
        {
            TourReviewSortOrder.Oldest => reviews.OrderBy(review => review.CreatedAt),
            TourReviewSortOrder.HighestRating => reviews.OrderByDescending(review => review.Rating).ThenByDescending(review => review.CreatedAt),
            TourReviewSortOrder.LowestRating => reviews.OrderBy(review => review.Rating).ThenByDescending(review => review.CreatedAt),
            _ => reviews.OrderByDescending(review => review.CreatedAt),
        };
    }
}
